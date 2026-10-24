using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoItemUseSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string ResultHash = "a8c142b1334a114c5ead9476dfede776ae9379e43483e2b644bd05e50613ee7e";
    const string RestoreAttributeResultHash = "faec307b9bb8b9b973e90633c0b84857fff992cba9992f6258191552708b21a7";
    const string StatChangePotionResultHash = "a3387e247e93c22fc143273ebbb41657afd904d0ac92a87814dfa74a21f523bf";
    const string SpellCastResultHash = "79ac58f23bd0a735423592b265e82ea06eead3ab645477a1f93d0bbff86810be";
    const string LevitationSpellCastResultHash = "49055c5790e22672c41f3c546a1d46c917b43076fbd446082166eaf48a632224";
    const string HealMediumSpellCastResultHash = "7beac74c4ef5715976ae1929e419555aae6648ffc766e75635fd672d62844aef";
    const string HealMajorSpellCastResultHash = "4f61e93d4b328653cadd3e85da486d68ff34b5681adde1ecbc53044348c4604d";
    const string IdentifySpellCastResultHash = "619ed8bf41d0496d210967e5b8a6fafc3361c03388d998e3aed551ba86a7ff7a";
    const string HealingSpellCastResultHash = "a0a5a0d518a7572095fcca461b4ef6022c21f4f597f08827c85eee8f69098297";
    const string RemoveCurseSpellCastResultHash = "46bf248cd27f06c6383871df280f79498bcb9b8a0860c3ae75c3cdc06ab541f6";
    const string PhaseDoorSpellCastResultHash = "2cca1e4b5b35040844f3504c4e929dd5995a193f85d41bac265d076cfca1c269";
    const string TeleportSpellCastResultHash = "85de777b5c97f4de7db37527e49bd1213ab913e7ba6e0cb3a99ebc0225138fb7";
    const string TeleportRoomEventResultHash = "a8e1302f219aa952a9e8c4e6c6f9e20cfe368b24aa25f640886e5d9dcbb6096b";
    const string NeutralizePoisonSpellCastResultHash = "25b99acf0da89d2bf706245c4503eec9970156547a3d669d6c8926e74e0070ea";
    const string DetectTrapsSpellCastResultHash = "0651eaf6ecacde3c4339a3101d576dbd8f5976d9db6f6e1dac2fe113a63a94cf";
    const string DetectObjectsSpellCastResultHash = "5e2700329a761cfd14dc1989b884aca085dece48f2bf8ff44742bd8b58c7d406";
    const string DetectMonstersSpellCastResultHash = "458158035913a97bb36ea6bde92816ff86c8d4d68cf6a40c748b9548c973f271";
    const string ShieldSpellCastResultHash = "80dd6b5c3a71986c3ba7bd7f38752d3c0b681ea21af432b4cd4c7f2e75db8a65";
    const string ResistanceSpellCastResultHash = "24180393535752f5dd2eb9b48da0c200e7bac884b095f9697854a0539180666e";
    const string RuneOfReturnSpellCastResultHash = "a3192e079b66690db5d828ac70a8806c452bc8890cf1248fc03f81b894ed24fa";
    const string SpellOverdrawResultHash = "ac50d1ee855b4b56aad0df2a591c48462875da7dc2f284fa0a3bc41c15291553";
    const string LightSpellResultHash = "fea1e229894da903b9b1a861d07f1bfcbd0ca89a35781155ac240a664f5f80ff";
    const string ClairvoyanceSpellResultHash = "ecaf0fb3bdad8d180b1d6199d7d357e8c490dd6289c69496ca11f84b1f509a31";
    const string MagicArrowSpellResultHash = "7b766bdd457fcac9e27624116d9a2c8ec91cbaae15e62a7d3b8292cbfb21db3d";
    const string ColdBoltSpellResultHash = "cd478fc8937ba14ac53c0a48965ddb10f0fe468832b6422d09a241f9f9b1b0cf";
    const string FireBoltSpellResultHash = "8e824b084152b8e893938a5e597bbd54c3736af7aa54ac7b95fa39db6f77c18e";
    const string LightningBoltSpellResultHash = "008553ca602d3297e3712bbd421ee7ca89309da23508bdbda279f574739774cf";
    const string ColdBallSpellResultHash = "aea2129786fb618205d3ef9eb740c1291835d6ba43d26d0d3136eddf1704339c";
    const string SleepMonsterSpellResultHash = "e2fddfe58c3c23b3c1ce85b094640a3d01798762094e73c472bf58c009246813";
    const string SlowMonsterSpellResultHash = "3671cea023dcef94a31a6e2e10da06f5422f650490bda09550380929e4f745bf";
    const string FireballSpellResultHash = "e35adc5da193676cf32f355f5e89da14467d0984302da6c4b9b7b6f6560edee7";
    const string BallLightningSpellResultHash = "a7f19a8e77df43e9393d3ea752c147921b39aced570d1f193175071f1408e4a7";
    const string HasteMonsterSpellResultHash = "934f59d7aec8379fda87ef59f19bd0a4ce299b5fc7dfa5f37fc3e163f9d7b0ea";
    const string TeleportAwaySpellResultHash = "2e84cb2daf2d2f506c212f91cce69a24e7d9f9409ced3ec55ee47d5c3a617cc7";
    const string CloneMonsterSpellResultHash = "f2ccd7c02f43f32438faecdea9e21a699bfedd1e2ac8a631f7e3b44d6b56b186";
    const string CreateTrapsSpellResultHash = "a802355740a8e472cf9a4a84ccfdf111fb3ee3546f51c39543919ab6e6b0b890";
    const string TransmogrifyMonsterSpellResultHash = "a47fa8d5b07a7d4be6399cfc51c1b009d3836d3b85d9537853e46807049b071c";

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1]; Require(image.Sha256 == SourceHash, "C2 item-use fixture belongs to a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-item-use-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash && root.GetProperty("resultSha256").GetString() == ResultHash &&
                root.GetProperty("traces").GetArrayLength() == 52,
            "C2 item-use fixture identity changed.");
        CheckClairvoyanceTargetFixture(image, root);
        CheckRestoreAttributeFixture(image);
        CheckStatChangePotionFixture(image);
        CheckSpellCastFixture(image);
        CheckLightSpellFixture(image);
        CheckClairvoyanceSpellFixture(image);
        CheckMagicArrowSpellFixture(image);
        CheckProjectileBoltSpellFixture(image, "episode-2-cold-bolt-spell-oracle.json.gz", ColdBoltSpellResultHash, 7, 3, 2, 8, "Cold Bolt", "cold-bolt");
        CheckProjectileBoltSpellFixture(image, "episode-2-fire-bolt-spell-oracle.json.gz", FireBoltSpellResultHash, 15, 4, 1, 12, "Fire Bolt", "fire-bolt");
        CheckProjectileBoltSpellFixture(image, "episode-2-lightning-bolt-spell-oracle.json.gz", LightningBoltSpellResultHash, 16, 4, 4, 10, "Lightning Bolt", "lightning-bolt");
        CheckProjectileBoltSpellFixture(image, "episode-2-cold-ball-spell-oracle.json.gz", ColdBallSpellResultHash, 13, 6, 2, 16, "Cold Ball", "cold-ball");
        CheckProjectileBoltSpellFixture(image, "episode-2-sleep-monster-spell-oracle.json.gz", SleepMonsterSpellResultHash, 23, 6, 0, 0, "Sleep Monster", "sleep-monster");
        CheckProjectileBoltSpellFixture(image, "episode-2-slow-monster-spell-oracle.json.gz", SlowMonsterSpellResultHash, 24, 6, 0, 0, "Slow Monster", "slow-monster");
        CheckProjectileBoltSpellFixture(image, "episode-2-fireball-spell-oracle.json.gz", FireballSpellResultHash, 28, 7, 1, 20, "Fireball", "fireball");
        CheckProjectileBoltSpellFixture(image, "episode-2-ball-lightning-spell-oracle.json.gz", BallLightningSpellResultHash, 29, 6, 4, 18, "Ball Lightning", "ball-lightning");
        CheckProjectileBoltSpellFixture(image, "episode-2-haste-monster-spell-oracle.json.gz", HasteMonsterSpellResultHash, 33, 9, 0, 0, "Haste Monster", "haste-monster");
        CheckProjectileBoltSpellFixture(image, "episode-2-teleport-away-spell-oracle.json.gz", TeleportAwaySpellResultHash, 34, 9, 0, 0, "Teleport Away", "teleport-away");
        CheckCloneMonsterSpellFixture(image);
        CheckCreateTrapsSpellFixture(image);
        CheckTransmogrifyMonsterSpellFixture(image);
        CheckSpellOverdrawFixture(image);
        CheckLevitationSpellCastFixture(image);
        CheckHealMediumSpellCastFixture(image);
        CheckHealMajorSpellCastFixture(image);
        CheckIdentifySpellCastFixture(image);
        CheckHealingSpellCastFixture(image);
        CheckRemoveCurseSpellCastFixture(image);
        CheckHealingSpellCastFixture(image);
        CheckPhaseDoorSpellCastFixture(image);
        CheckTeleportSpellCastFixture(image);
        CheckNeutralizePoisonSpellCastFixture(image);
        CheckDetectTrapsSpellCastFixture(image);
        CheckDetectObjectsSpellCastFixture(image);
        CheckDetectMonstersSpellCastFixture(image);
        CheckShieldSpellCastFixture(image);
        CheckResistanceSpellCastFixture(image);
        CheckRuneOfReturnSpellCastFixture(image);
        foreach ((string traceName, string message) in new[]
                 {
                     ("levitationExpiry", EpisodeTwoItemUseRules.LevitationExpiredMessage),
                     ("detectMonstersExpiry", EpisodeTwoItemUseRules.DetectMonstersExpiredMessage)
                 })
        {
            JsonElement expiry = root.GetProperty(traceName), expirySetup = expiry.GetProperty("setup");
            Require(expiry.GetProperty("nativeReturn").GetInt32() == 1 && expiry.GetProperty("statusCalls")[0][1].GetString() == message,
                $"C2 native {traceName} day-rollover callback changed.");
            foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "effectSlice", "counterSlice" })
            {
                JsonElement slice = expirySetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 {traceName} {key} instruction slice changed.");
            }
            byte[] expiryData = Convert.FromHexString(expiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
            string? expiryMessage = null;
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(expiryData, 1, allowKnownDayEffectTick: true,
                dayEffectExpired: messageText => expiryMessage = messageText);
            byte[] expectedExpiryData = Convert.FromHexString(expiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(expiryData.AsSpan(0, 0x5000).SequenceEqual(expectedExpiryData.AsSpan(0, 0x5000)) && expiryMessage == message,
                $"C2 {traceName} counter, timer or calendar differs from native.");
        }

        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        Require(trace.GetProperty("name").GetString() == "generated-detect-monsters-potion" &&
                trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You sense monsters",
            "C2 native Detect Monsters potion result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "queueSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native item-use {key} instruction slice changed.");
        }

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        byte[] beforeData = world.Player.Data.ToArray();
        ushort handle = setup.GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(session.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
            "C2 captured Detect Monsters potion is not exposed as a usable unknown potion.");
        EpisodeTwoItemUseResult result = session.Use(handle);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Message == "You sense monsters" && result.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                world.Player.Data[0x3D7C] == expectedData[0x3D7C] &&
                world.Player.Data.AsSpan(0x4A48, 2).SequenceEqual(expectedData.AsSpan(0x4A48, 2)) &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4F1E, 10).SequenceEqual(expectedData.AsSpan(0x4F1E, 10)),
            "C2 managed Detect Monsters potion message, inventory or globals differ from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        JsonElement noEffect = root.GetProperty("traces")[2], noEffectSetup = noEffect.GetProperty("setup");
        Require(noEffect.GetProperty("name").GetString() == "heal-minor-potion-no-effect" &&
                noEffect.GetProperty("nativeReturn").GetInt32() == 0 &&
                noEffect.GetProperty("statusCalls")[0][1].GetString() == "Nothing happens...",
            "C2 native no-effect potion result changed.");
        foreach (string key in new[] { "useSlice", "queueSlice" })
        {
            JsonElement slice = noEffectSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native no-effect item-use {key} instruction slice changed.");
        }
        world = RestoreWorld(noEffect.GetProperty("before"));
        handle = noEffectSetup.GetProperty("itemHandle").GetUInt16();
        var noEffectSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(noEffectSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "Elixir of Heal Minor Wounds" && item.CanUse),
            "C2 captured no-effect potion is not exposed in the level-two bag.");
        EpisodeTwoItemUseResult noEffectResult = noEffectSession.Use(handle);
        world = noEffectSession.World;
        expectedData = Convert.FromHexString(noEffect.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(noEffectResult.Message == "Nothing happens..." && noEffectResult.State.Bag.Any(item => item.Handle == handle) &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed no-effect potion message, retention, clock, calendar or RNG differs from native.");
        CompareRecords(new ItemStore(world, image).Records, noEffect.GetProperty("after").GetProperty("allocations"));

        JsonElement water = root.GetProperty("traces")[3], waterSetup = water.GetProperty("setup");
        Require(water.GetProperty("name").GetString() == "generated-distillation-of-water" &&
                water.GetProperty("nativeReturn").GetInt32() == 1 &&
                water.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.NoEffectMessage,
            "C2 native Distillation of Water result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "knowledgeSlice", "queueSlice" })
        {
            JsonElement slice = waterSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Distillation of Water {key} instruction slice changed.");
        }
        world = RestoreWorld(water.GetProperty("before"));
        handle = waterSetup.GetProperty("itemHandle").GetUInt16();
        var waterSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(waterSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
            "C2 generated Distillation of Water is not exposed as a usable unknown potion.");
        EpisodeTwoItemUseResult waterResult = waterSession.Use(handle);
        world = waterSession.World;
        expectedData = Convert.FromHexString(water.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(waterResult.Message == EpisodeTwoItemUseRules.NoEffectMessage && waterResult.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                world.Player.Data[0x3D7C] == expectedData[0x3D7C] &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed Distillation of Water message, consumption, discovery, time, calendar or RNG differs from native.");
        CompareRecords(new ItemStore(world, image).Records, water.GetProperty("after").GetProperty("allocations"));

        JsonElement objects = root.GetProperty("traces")[4], objectsSetup = objects.GetProperty("setup");
        Require(objects.GetProperty("name").GetString() == "generated-detect-objects-potion" &&
                objects.GetProperty("nativeReturn").GetInt32() == 1 &&
                objects.GetProperty("statusCalls")[0][0].GetInt32() == 0 &&
                objects.GetProperty("statusCalls")[0][1].GetString() == "You sense objects" &&
                objects.GetProperty("revealedCells").GetArrayLength() == 2,
            "C2 native Detect Objects potion result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "objectScanSlice", "knowledgeSlice", "queueSlice" })
        {
            JsonElement slice = objectsSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Detect Objects {key} instruction slice changed.");
        }
        world = RestoreWorld(objects.GetProperty("before"));
        handle = objectsSetup.GetProperty("itemHandle").GetUInt16();
        var objectsSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(objectsSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
            "C2 generated Detect Objects is not exposed as a usable unknown potion.");
        EpisodeTwoItemUseResult objectsResult = objectsSession.Use(handle);
        world = objectsSession.World;
        expectedData = Convert.FromHexString(objects.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(objectsResult.Message == "You sense objects" && objectsResult.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                world.Player.Data[0x3D7C] == expectedData[0x3D7C] &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed Detect Objects reveal, message, consumption, discovery, time, calendar or RNG differs from native.");
        CompareRecords(new ItemStore(world, image).Records, objects.GetProperty("after").GetProperty("allocations"));

        for (int index = 5; index < 11; index++)
        {
            JsonElement mana = root.GetProperty("traces")[index], manaSetup = mana.GetProperty("setup");
            ushort subtype = manaSetup.GetProperty("factorySubtype").GetUInt16();
            short maximumMana = manaSetup.GetProperty("maximumMana").GetInt16();
            short expectedMana = manaSetup.GetProperty("expectedMana").GetInt16();
            Require(mana.GetProperty("name").GetString() == $"generated-mana-potion-subtype-{subtype}-max-{maximumMana}" &&
                    mana.GetProperty("nativeReturn").GetInt32() == 1 &&
                    mana.GetProperty("statusCalls")[0][1].GetString() == "You feel full of mystic power!",
                $"C2 native mana potion result changed for subtype {subtype}, maximum {maximumMana}.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = manaSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 mana potion {key} instruction slice changed.");
            }
            world = RestoreWorld(mana.GetProperty("before"));
            handle = manaSetup.GetProperty("itemHandle").GetUInt16();
            var manaSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            Require(manaSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
                $"C2 generated mana potion subtype {subtype} is not exposed as a usable unknown potion.");
            EpisodeTwoItemUseResult manaResult = manaSession.Use(handle);
            world = manaSession.World;
            expectedData = Convert.FromHexString(mana.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(manaResult.Message == "You feel full of mystic power!" && manaResult.State.Bag.All(item => item.Handle != handle) &&
                    ItemStore.Word(world.Player.Data, 0x4E06) == expectedMana &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data.AsSpan(0x3D7C, 4).SequenceEqual(expectedData.AsSpan(0x3D7C, 4)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed mana potion subtype {subtype} differs from native at maximum mana {maximumMana}.");
            CompareRecords(new ItemStore(world, image).Records, mana.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 11; index < 23; index++)
        {
            JsonElement heal = root.GetProperty("traces")[index], healSetup = heal.GetProperty("setup");
            ushort initialHealth = healSetup.GetProperty("health").GetUInt16();
            ushort expectedHealth = healSetup.GetProperty("expectedHealth").GetUInt16();
            int subtype = healSetup.GetProperty("factorySubtype").GetInt32();
            int kind = healSetup.GetProperty("factoryKind").GetInt32();
            string itemKind = kind == 1 ? "potion" : "scroll";
            string itemName = kind == 1 ? "A Potion" : "A Scroll";
            string effect = subtype is 2 or 5 ? "Heal Minor Wounds" : "Heal Medium Wounds";
            Require(heal.GetProperty("name").GetString() == $"generated-{itemKind}-{effect.ToLowerInvariant().Replace(' ', '-')}-health-{initialHealth}" &&
                    heal.GetProperty("nativeReturn").GetInt32() == 1 &&
                    heal.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                $"C2 native {effect} {itemKind} result changed at {initialHealth}/{healSetup.GetProperty("maximumHealth").GetUInt16()} health.");
            foreach (string key in new[] { "factorySlice", "useSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = healSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 {effect} {itemKind} {key} instruction slice changed.");
            }
            world = RestoreWorld(heal.GetProperty("before"));
            handle = healSetup.GetProperty("itemHandle").GetUInt16();
            var healSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            Require(healSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == itemName && item.CanUse),
                $"C2 generated {effect} {itemKind} is not exposed as a usable unknown item.");
            EpisodeTwoItemUseResult healResult = healSession.Use(handle);
            world = healSession.World;
            expectedData = Convert.FromHexString(heal.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(healResult.Message == "You feel healthier!" && healResult.State.Bag.All(item => item.Handle != handle) &&
                    ItemStore.Word(world.Player.Data, 0x4E02) == expectedHealth &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data.AsSpan(kind == 1 ? 0x3D7C : 0x3D8C, subtype / 8 + 1)
                        .SequenceEqual(expectedData.AsSpan(kind == 1 ? 0x3D7C : 0x3D8C, subtype / 8 + 1)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed {effect} {itemKind} use differs from native at {initialHealth}/{healSetup.GetProperty("maximumHealth").GetUInt16()} health.");
            CompareRecords(new ItemStore(world, image).Records, heal.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 29; index < 37; index++)
        {
            JsonElement heal = root.GetProperty("traces")[index], healSetup = heal.GetProperty("setup");
            ushort initialHealth = healSetup.GetProperty("health").GetUInt16();
            ushort expectedHealth = healSetup.GetProperty("expectedHealth").GetUInt16();
            int subtype = healSetup.GetProperty("factorySubtype").GetInt32();
            string effect = subtype == 16 ? "Heal Major Wounds" : "Healing";
            Require(heal.GetProperty("name").GetString() == $"generated-potion-{effect.ToLowerInvariant().Replace(' ', '-')}-health-{initialHealth}" &&
                    heal.GetProperty("nativeReturn").GetInt32() == 1 &&
                    heal.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                $"C2 native {effect} potion result changed at {initialHealth}/{healSetup.GetProperty("maximumHealth").GetUInt16()} health.");
            foreach (string key in new[] { "factorySlice", "useSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = healSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 {effect} potion {key} instruction slice changed.");
            }
            world = RestoreWorld(heal.GetProperty("before"));
            handle = healSetup.GetProperty("itemHandle").GetUInt16();
            var healSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            Require(healSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
                $"C2 generated {effect} potion is not exposed as a usable unknown item.");
            var before = healSession.Snapshot();
            EpisodeTwoItemUseResult healResult = healSession.Use(handle);
            world = healSession.World;
            expectedData = Convert.FromHexString(heal.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(healResult.Message == "You feel healthier!" && healResult.State.Bag.All(item => item.Handle != handle) &&
                    healResult.State.Clock - before.Clock == 100 && ItemStore.Word(world.Player.Data, 0x4E02) == expectedHealth &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data.AsSpan(0x3D7C, 4).SequenceEqual(expectedData.AsSpan(0x3D7C, 4)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed {effect} potion use differs from native at {initialHealth}/{healSetup.GetProperty("maximumHealth").GetUInt16()} health.");
            CompareRecords(new ItemStore(world, image).Records, heal.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 37; index < 42; index++)
        {
            JsonElement mapScroll = root.GetProperty("traces")[index], mapSetup = mapScroll.GetProperty("setup");
            int subtype = mapSetup.GetProperty("factorySubtype").GetInt32();
            string itemName = subtype == 18 ? "Scroll of Map Quadrant" : "Scroll of Map Level";
            string expectedTraceName = subtype == 18
                ? $"generated-map-quadrant-scroll-{mapSetup.GetProperty("playerPosition")[0].GetInt32()}-{mapSetup.GetProperty("playerPosition")[1].GetInt32()}"
                : "generated-map-level-scroll";
            Require(mapScroll.GetProperty("name").GetString() == expectedTraceName &&
                    mapSetup.GetProperty("factoryKind").GetInt32() == 2 && mapScroll.GetProperty("nativeReturn").GetInt32() == 1 &&
                    mapScroll.GetProperty("statusCalls")[0][1].GetString() == "You feel knowledgable!",
                $"C2 native {itemName} result changed.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "mapRevealSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = mapSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 {itemName} {key} instruction slice changed.");
            }
            world = RestoreWorld(mapScroll.GetProperty("before"));
            handle = mapSetup.GetProperty("itemHandle").GetUInt16();
            var mapSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            var mapBefore = mapSession.Snapshot();
            Require(mapBefore.Bag.Any(item => item.Handle == handle && item.Name == "A Scroll" && item.CanUse),
                $"C2 generated {itemName} is not exposed as a usable scroll: expected handle {handle:x4}; bag=" +
                string.Join(";", mapBefore.Bag.Select(item => $"{item.Handle:x4}:{item.Name}:{item.CanUse}")));
            EpisodeTwoItemUseResult mapResult = mapSession.Use(handle);
            world = mapSession.World;
            expectedData = Convert.FromHexString(mapScroll.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(mapResult.Message == "You feel knowledgable!" && mapResult.State.Bag.All(item => item.Handle != handle) &&
                    mapResult.State.Clock - mapBefore.Clock == 100 &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data.AsSpan(0x3D8C, 5).SequenceEqual(expectedData.AsSpan(0x3D8C, 5)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed {itemName} revealed map, message, knowledge, time, RNG or consumption differs from native.");
            CompareRecords(new ItemStore(world, image).Records, mapScroll.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 42; index < 44; index++)
        {
            JsonElement book = root.GetProperty("traces")[index], bookSetup = book.GetProperty("setup");
            bool alreadyKnown = bookSetup.GetProperty("alreadyKnown").GetBoolean();
            int spellIndex = bookSetup.GetProperty("spellIndex").GetInt32();
            string spellName = spellIndex == 1 ? "Detect Objects" : throw new InvalidDataException("Unexpected C2 spell-learning fixture index.");
            string itemName = alreadyKnown ? $"Spell Book: {spellName}" : "A Book of Spells";
            string itemMessage = book.GetProperty("statusCalls")[0][1].GetString()!;
            Require(book.GetProperty("name").GetString() == (alreadyKnown ? "generated-spell-learning-book-known" : "generated-spell-learning-book") &&
                    book.GetProperty("nativeReturn").GetInt32() == 1 && book.GetProperty("statusCalls").GetArrayLength() == 1,
                $"C2 native spell-learning book result changed for known={alreadyKnown}.");
            foreach (string key in new[] { "factorySlice", "useSlice", "spellLearnSlice", "spellMenuSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = bookSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 spell-learning book {key} instruction slice changed.");
            }
            world = RestoreWorld(book.GetProperty("before"));
            handle = bookSetup.GetProperty("itemHandle").GetUInt16();
            Require(EpisodeTwoItemUseRules.IsSpellLearningBook(world.Player.Items[handle]),
                $"C2 native spell-learning fixture record is not recognized: {Convert.ToHexStringLower(world.Player.Items[handle])}.");
            var bookSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            var bookBefore = bookSession.Snapshot();
            Require(bookBefore.Bag.Any(item => item.Handle == handle && item.Name == itemName && item.CanUse),
                $"C2 generated spell-learning book name or use gate differs for known={alreadyKnown}.");
            EpisodeTwoItemUseResult bookResult = bookSession.Use(handle);
            world = bookSession.World;
            expectedData = Convert.FromHexString(book.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(bookResult.Message == itemMessage && bookResult.State.Bag.All(item => item.Handle != handle) &&
                    bookResult.State.Clock - bookBefore.Clock == 100 &&
                    world.Player.Data.AsSpan(0x558, 480).SequenceEqual(expectedData.AsSpan(0x558, 480)) &&
                    world.Player.Data.AsSpan(0x73A, 20).SequenceEqual(expectedData.AsSpan(0x73A, 20)) &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data.AsSpan(0x3D8C, 4).SequenceEqual(expectedData.AsSpan(0x3D8C, 4)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed spell-learning book use differs from native for known={alreadyKnown}.");
            CompareRecords(new ItemStore(world, image).Records, book.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 44; index < 46; index++)
        {
            JsonElement levitation = root.GetProperty("traces")[index], levitationSetup = levitation.GetProperty("setup");
            bool potion = levitationSetup.GetProperty("factoryKind").GetInt32() == 1;
            Require(levitation.GetProperty("name").GetString() == (potion ? "generated-levitation-potion" : "generated-levitation-scroll") &&
                    levitation.GetProperty("nativeReturn").GetInt32() == 1 &&
                    levitation.GetProperty("statusCalls")[0][1].GetString() == "You float into the air!" &&
                    levitationSetup.GetProperty("duration").GetInt32() == (potion ? 30 : 15),
                $"C2 native Levitation {(potion ? "potion" : "scroll")} result changed.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = levitationSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Levitation {key} instruction slice changed.");
            }
            world = RestoreWorld(levitation.GetProperty("before"));
            handle = levitationSetup.GetProperty("itemHandle").GetUInt16();
            var levitationSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            string expectedName = potion ? "A Potion" : "A Scroll";
            var levitationBefore = levitationSession.Snapshot();
            Require(levitationBefore.Bag.Any(item => item.Handle == handle && item.Name == expectedName && item.CanUse),
                $"C2 generated Levitation {(potion ? "potion" : "scroll")} is not exposed as usable.");
            EpisodeTwoItemUseResult levitationResult = levitationSession.Use(handle);
            world = levitationSession.World;
            expectedData = Convert.FromHexString(levitation.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(levitationResult.Message == "You float into the air!" && levitationResult.State.Bag.All(item => item.Handle != handle) &&
                    levitationResult.State.Clock - levitationBefore.Clock == 100 &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data[potion ? 0x3D7C : 0x3D8D] == expectedData[potion ? 0x3D7C : 0x3D8D] &&
                    ItemStore.Word(world.Player.Data, 0x4A34) == ItemStore.Word(expectedData, 0x4A34) &&
                    world.Player.Data.AsSpan(0x4F1E, 10).SequenceEqual(expectedData.AsSpan(0x4F1E, 10)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed Levitation {(potion ? "potion" : "scroll")} message, timer, discovery, time, RNG or consumption differs from native.");
            CompareRecords(new ItemStore(world, image).Records, levitation.GetProperty("after").GetProperty("allocations"));
            if (potion)
            {
                Require(levitationSession.Move(1).Moved && levitationSession.Move(1).Moved,
                    "C2 Levitation item did not permit the two captured level-two corridor moves before the day boundary.");
                EpisodeTwoMoveResult expiryMove = levitationSession.Move(1);
                world = levitationSession.World;
                Require(expiryMove.Moved && expiryMove.Message is null &&
                        ItemStore.Word(world.Player.Data, 0x4A34) == 1 && ItemStore.Word(world.Player.Data, 0x4F1E) == 29 &&
                        world.Player.Data.AsSpan(0x4F20, 8).SequenceEqual(expectedData.AsSpan(0x4F20, 8)),
                    "C2 movement day rollover did not decrement the active Levitation timer without firing its expiry callback.");
            }
        }

        JsonElement refusedLevitation = root.GetProperty("traces")[44];
        RecoveredEpisodeTwoStartWorld activeEffectWorld = RestoreWorld(refusedLevitation.GetProperty("before"));
        ushort activeEffectHandle = refusedLevitation.GetProperty("setup").GetProperty("itemHandle").GetUInt16();
        activeEffectWorld.Player.Data[0x4A34] = 1;
        activeEffectWorld.Player.Data[0x4F1E] = 30;
        byte[] activeEffectData = activeEffectWorld.Player.Data.ToArray();
        var activeEffectRecords = new ItemStore(activeEffectWorld, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool activeEffectRefused = false;
        try { _ = new EpisodeTwoStartSession(image, activeEffectWorld, importedPartOne: false, showPartOneStory: false).Use(activeEffectHandle); }
        catch (NotSupportedException ex) when (ex.Message.Contains("existing timed effect is not recovered", StringComparison.Ordinal)) { activeEffectRefused = true; }
        var afterActiveEffectRecords = new ItemStore(activeEffectWorld, image).Records;
        Require(activeEffectRefused && activeEffectWorld.Player.Data.AsSpan().SequenceEqual(activeEffectData) &&
                activeEffectRecords.Count == afterActiveEffectRecords.Count &&
                activeEffectRecords.All(pair => afterActiveEffectRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Levitation use with an active effect did not refuse without mutation.");

        JsonElement activeLevitation = root.GetProperty("traces")[51];
        Require(activeLevitation.GetProperty("name").GetString() == "generated-levitation-potion-active" &&
                activeLevitation.GetProperty("nativeReturn").GetInt32() == 1 &&
                activeLevitation.GetProperty("statusCalls").GetArrayLength() == 0,
            "C2 native active Levitation potion result changed.");
        RecoveredEpisodeTwoStartWorld activeLevitationWorld = RestoreWorld(activeLevitation.GetProperty("before"));
        ushort activeLevitationHandle = activeLevitation.GetProperty("setup").GetProperty("itemHandle").GetUInt16();
        var activeLevitationSession = new EpisodeTwoStartSession(image, activeLevitationWorld, importedPartOne: false, showPartOneStory: false);
        var activeLevitationBefore = activeLevitationSession.Snapshot();
        EpisodeTwoItemUseResult activeLevitationResult = activeLevitationSession.Use(activeLevitationHandle);
        activeLevitationWorld = activeLevitationSession.World;
        expectedData = Convert.FromHexString(activeLevitation.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(activeLevitationResult.Messages.Length == 0 && activeLevitationResult.State.Bag.All(item => item.Handle != activeLevitationHandle) &&
                activeLevitationResult.State.Clock - activeLevitationBefore.Clock == 100 &&
                ItemStore.Word(activeLevitationWorld.Player.Data, 0x4A34) == 2 &&
                activeLevitationWorld.Player.Data.AsSpan(0x4F1E, 10).SequenceEqual(expectedData.AsSpan(0x4F1E, 10)) &&
                activeLevitationWorld.Player.Data.AsSpan(0x4DEC, 2).SequenceEqual(expectedData.AsSpan(0x4DEC, 2)) &&
                activeLevitationWorld.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                activeLevitationWorld.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                activeLevitationWorld.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                activeLevitationWorld.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 active Levitation potion stack, message, time, RNG or consumption differs from native.");
        CompareRecords(new ItemStore(activeLevitationWorld, image).Records, activeLevitation.GetProperty("after").GetProperty("allocations"));

        JsonElement detectScroll = root.GetProperty("traces")[23], detectScrollSetup = detectScroll.GetProperty("setup");
        Require(detectScroll.GetProperty("name").GetString() == "generated-detect-monsters-scroll" &&
                detectScroll.GetProperty("nativeReturn").GetInt32() == 1 &&
                detectScroll.GetProperty("statusCalls")[0][1].GetString() == "You sense monsters",
            "C2 native Detect Monsters scroll result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "knowledgeSlice", "queueSlice" })
        {
            JsonElement slice = detectScrollSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Detect Monsters scroll {key} instruction slice changed.");
        }
        world = RestoreWorld(detectScroll.GetProperty("before"));
        handle = detectScrollSetup.GetProperty("itemHandle").GetUInt16();
        var detectScrollSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(detectScrollSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Scroll" && item.CanUse),
            "C2 generated Detect Monsters scroll is not exposed as a usable unknown scroll.");
        EpisodeTwoItemUseResult detectScrollResult = detectScrollSession.Use(handle);
        world = detectScrollSession.World;
        expectedData = Convert.FromHexString(detectScroll.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(detectScrollResult.Message == "You sense monsters" && detectScrollResult.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                world.Player.Data.AsSpan(0x3D8D, 1).SequenceEqual(expectedData.AsSpan(0x3D8D, 1)) &&
                world.Player.Data.AsSpan(0x4A48, 2).SequenceEqual(expectedData.AsSpan(0x4A48, 2)) &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4F1E, 10).SequenceEqual(expectedData.AsSpan(0x4F1E, 10)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed Detect Monsters scroll message, consumption, discovery, timer, time, calendar or RNG differs from native.");
        CompareRecords(new ItemStore(world, image).Records, detectScroll.GetProperty("after").GetProperty("allocations"));

        JsonElement phaseDoor = root.GetProperty("traces")[24], phaseDoorSetup = phaseDoor.GetProperty("setup");
        Require(phaseDoor.GetProperty("name").GetString() == "generated-phase-door-scroll" &&
                phaseDoor.GetProperty("nativeReturn").GetInt32() == 0 && phaseDoor.GetProperty("statusCalls").GetArrayLength() == 0 &&
                phaseDoorSetup.GetProperty("factorySubtype").GetInt32() == 6 && phaseDoorSetup.GetProperty("factoryKind").GetInt32() == 2 &&
                phaseDoorSetup.GetProperty("randomSeed").GetInt32() == 1 && phaseDoorSetup.GetProperty("actorFlags").GetInt32() == 0x0202 &&
                phaseDoorSetup.GetProperty("viewportWidth").GetInt32() == 12 && phaseDoorSetup.GetProperty("viewportHeight").GetInt32() == 10 &&
                phaseDoorSetup.GetProperty("viewportLeft").GetInt32() == 5 && phaseDoorSetup.GetProperty("viewportTop").GetInt32() == 15,
            "C2 native room-marked Phase Door scroll result or viewport setup changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "dispatchSlice", "phaseDoorSlice", "destinationSlice", "knowledgeSlice", "queueSlice" })
        {
            JsonElement slice = phaseDoorSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Phase Door {key} instruction slice changed.");
        }
        world = RestoreWorld(phaseDoor.GetProperty("before"));
        byte[] phaseDoorBeforeData = world.Player.Data;
        Require(ItemStore.Word(phaseDoorBeforeData, 0x4A64) == 12 && ItemStore.Word(phaseDoorBeforeData, 0x4E6E) == 10 &&
                ItemStore.Word(phaseDoorBeforeData, 0x3D92) == 5 && ItemStore.Word(phaseDoorBeforeData, 0x4CEE) == 15 &&
                ItemStore.Word(phaseDoorBeforeData, 0x4EE4) == 17 && ItemStore.Word(phaseDoorBeforeData, 0x3D06) == 25,
            "C2 native Phase Door scroll fixture viewport bounds disagree with setup.");
        handle = phaseDoorSetup.GetProperty("itemHandle").GetUInt16();
        var phaseDoorSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        var phaseDoorBefore = phaseDoorSession.Snapshot();
        Require(phaseDoorBefore.Bag.Any(item => item.Handle == handle && item.Name == "A Scroll" && item.CanUse),
            "C2 generated Phase Door scroll is not exposed as a usable scroll.");
        EpisodeTwoItemUseResult phaseDoorResult = phaseDoorSession.Use(handle);
        world = phaseDoorSession.World;
        expectedData = Convert.FromHexString(phaseDoor.GetProperty("after").GetProperty("dataSegment").GetString()!);
        int phaseDoorCell = 0x0CF2 + (expectedData[0x4E22] * 64 + expectedData[0x4E23]) * 3;
        bool phaseDoorMatches = expectedData[0x4E23] == 2 && expectedData[0x4E22] == 14 &&
                (expectedData[phaseDoorCell + 1] & 0x20) != 0 && (expectedData[phaseDoorCell + 1] & 0x08) == 0 &&
                phaseDoorResult.Message.Length == 0 && phaseDoorResult.State.Bag.All(item => item.Handle != handle) &&
                phaseDoorResult.State.X == expectedData[0x4E23] && phaseDoorResult.State.Y == expectedData[0x4E22] &&
                phaseDoorResult.State.Clock - phaseDoorBefore.Clock == 100 &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 1).SequenceEqual(expectedData.AsSpan(0x3D0A, 1)) &&
                world.Player.Data[0x3D8C] == expectedData[0x3D8C] &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4E22, 4).SequenceEqual(expectedData.AsSpan(0x4E22, 4)) &&
                world.Player.Data.AsSpan(0x4A64, 2).SequenceEqual(expectedData.AsSpan(0x4A64, 2)) &&
                world.Player.Data.AsSpan(0x4E6E, 2).SequenceEqual(expectedData.AsSpan(0x4E6E, 2)) &&
                new[] { 0x3D92, 0x4EE4, 0x4CEE, 0x3D06 }.All(offset =>
                    ItemStore.Word(world.Player.Data, offset) == ItemStore.Word(expectedData, offset)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4));
        Require(phaseDoorMatches,
            "C2 managed Phase Door position, viewport, map reveal, identification, time, RNG or consumption differs from native.");
        CompareRecords(new ItemStore(world, image).Records, phaseDoor.GetProperty("after").GetProperty("allocations"));

        JsonElement detectObjectsScroll = root.GetProperty("traces")[25], detectObjectsScrollSetup = detectObjectsScroll.GetProperty("setup");
        Require(detectObjectsScroll.GetProperty("name").GetString() == "generated-detect-objects-scroll" &&
                detectObjectsScroll.GetProperty("nativeReturn").GetInt32() == 1 &&
                detectObjectsScroll.GetProperty("statusCalls")[0][1].GetString() == "You sense objects" &&
                detectObjectsScrollSetup.GetProperty("factorySubtype").GetInt32() == 7 &&
                detectObjectsScrollSetup.GetProperty("factoryKind").GetInt32() == 2,
            "C2 native Detect Objects scroll result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "objectScanSlice", "knowledgeSlice", "queueSlice" })
        {
            JsonElement slice = detectObjectsScrollSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Detect Objects scroll {key} instruction slice changed.");
        }
        world = RestoreWorld(detectObjectsScroll.GetProperty("before"));
        handle = detectObjectsScrollSetup.GetProperty("itemHandle").GetUInt16();
        var detectObjectsScrollSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        var detectObjectsScrollBefore = detectObjectsScrollSession.Snapshot();
        Require(detectObjectsScrollBefore.Bag.Any(item => item.Handle == handle && item.Name == "A Scroll" && item.CanUse),
            "C2 generated Detect Objects scroll is not exposed as a usable scroll.");
        EpisodeTwoItemUseResult detectObjectsScrollResult = detectObjectsScrollSession.Use(handle);
        world = detectObjectsScrollSession.World;
        expectedData = Convert.FromHexString(detectObjectsScroll.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(detectObjectsScrollResult.Message == "You sense objects" && detectObjectsScrollResult.State.Bag.All(item => item.Handle != handle) &&
                detectObjectsScrollResult.State.Clock - detectObjectsScrollBefore.Clock == 100 &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 1).SequenceEqual(expectedData.AsSpan(0x3D0A, 1)) &&
                world.Player.Data[0x3D8C] == expectedData[0x3D8C] &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed Detect Objects scroll scan, identification, time, RNG or consumption differs from native.");
        CompareRecords(new ItemStore(world, image).Records, detectObjectsScroll.GetProperty("after").GetProperty("allocations"));

        for (int index = 26; index < 29; index++)
        {
            JsonElement traps = root.GetProperty("traces")[index], trapsSetup = traps.GetProperty("setup");
            bool farCase = index != 26, potion = index == 28;
            string traceName = index switch
            {
                26 => "generated-detect-traps-scroll",
                27 => "generated-detect-traps-scroll-near-and-far",
                _ => "generated-detect-traps-potion-near-and-far"
            };
            Require(traps.GetProperty("name").GetString() == traceName &&
                    traps.GetProperty("nativeReturn").GetInt32() == 1 &&
                    traps.GetProperty("statusCalls")[0][1].GetString() == "You sense traps" &&
                    trapsSetup.GetProperty("factorySubtype").GetInt32() == (potion ? 8 : 9) &&
                    trapsSetup.GetProperty("factoryKind").GetInt32() == (potion ? 1 : 2),
                "C2 native Detect Traps consumable result changed.");
            string[] sliceKeys = potion
                ? ["factorySlice", "useSlice", "effectSlice", "trapScanSlice", "distanceSlice", "categorySlice", "knowledgeSlice", "queueSlice"]
                : ["factorySlice", "useSlice", "effectSlice", "dispatchSlice", "trapScanSlice", "distanceSlice", "categorySlice", "knowledgeSlice", "queueSlice"];
            foreach (string key in sliceKeys)
            {
                JsonElement slice = trapsSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Detect Traps scroll {key} instruction slice changed.");
            }
            world = RestoreWorld(traps.GetProperty("before"));
            handle = trapsSetup.GetProperty("itemHandle").GetUInt16();
            var trapsSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            var trapsBefore = trapsSession.Snapshot();
            Require(trapsBefore.Bag.Any(item => item.Handle == handle && item.Name == (potion ? "A Potion" : "A Scroll") && item.CanUse),
                $"C2 generated Detect Traps {(potion ? "potion" : "scroll")} is not exposed as usable.");
            EpisodeTwoItemUseResult trapsResult = trapsSession.Use(handle);
            world = trapsSession.World;
            expectedData = Convert.FromHexString(traps.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(trapsResult.Message == "You sense traps" && trapsResult.State.Bag.All(item => item.Handle != handle) &&
                    trapsResult.State.Clock - trapsBefore.Clock == 100 &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data[0x3D8D] == expectedData[0x3D8D] &&
                    world.Player.Data.AsSpan(0x3D0A, 1).SequenceEqual(expectedData.AsSpan(0x3D0A, 1)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed Detect Traps {(potion ? "potion" : "scroll")} {(farCase ? "far-cell RNG" : "ordinary map")}, visibility, identification, time or consumption differs from native.");
            if (farCase)
                Require(world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(Convert.FromHexString("fed06db7")),
                    "C2 native distant-trap scan no longer advances its exact seeded RNG state.");
            CompareRecords(new ItemStore(world, image).Records, traps.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 46; index < 48; index++)
        {
            JsonElement poisonTrace = root.GetProperty("traces")[index], poisonTraceSetup = poisonTrace.GetProperty("setup");
            byte subtype = index == 46 ? (byte)11 : (byte)15, kind = index == 46 ? (byte)1 : (byte)2;
            string label = kind == 1 ? "potion" : "scroll";
            Require(poisonTrace.GetProperty("name").GetString() == $"generated-neutralize-poison-{label}" &&
                    poisonTrace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    poisonTrace.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.NeutralizePoisonMessage &&
                    poisonTraceSetup.GetProperty("factorySubtype").GetByte() == subtype &&
                    poisonTraceSetup.GetProperty("factoryKind").GetByte() == kind,
                $"C2 native Neutralize Poison {label} result changed.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "queueSlice" })
            {
                JsonElement slice = poisonTraceSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Neutralize Poison {label} {key} instruction slice changed.");
            }
            RecoveredEpisodeTwoStartWorld tracePoisonWorld = RestoreWorld(poisonTrace.GetProperty("before"));
            ushort tracePoisonHandle = poisonTraceSetup.GetProperty("itemHandle").GetUInt16();
            var tracePoisonSession = new EpisodeTwoStartSession(image, tracePoisonWorld, importedPartOne: false, showPartOneStory: false);
            var poisonBefore = tracePoisonSession.Snapshot();
            Require(poisonBefore.Bag.Any(item => item.Handle == tracePoisonHandle && item.Name == (kind == 1 ? "A Potion" : "A Scroll") && item.CanUse),
                $"C2 Neutralize Poison {label} is not exposed as a usable unknown item.");
            EpisodeTwoItemUseResult poisonResult = tracePoisonSession.Use(tracePoisonHandle);
            tracePoisonWorld = tracePoisonSession.World;
            expectedData = Convert.FromHexString(poisonTrace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(poisonResult.Message == EpisodeTwoItemUseRules.NeutralizePoisonMessage && poisonResult.State.Bag.All(item => item.Handle != tracePoisonHandle) &&
                    poisonResult.State.Clock - poisonBefore.Clock == 100 &&
                    tracePoisonWorld.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    tracePoisonWorld.Player.Data.AsSpan(0x3D7C, 2).SequenceEqual(expectedData.AsSpan(0x3D7C, 2)) &&
                    tracePoisonWorld.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    tracePoisonWorld.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 Neutralize Poison {label} message, discovery, time, RNG or consumption differs from native.");
            if (kind == 1)
            {
                ushort[] queueHandles = poisonTraceSetup.GetProperty("poisonQueueHandles").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                Require(queueHandles.Length == 2 && !queueHandles.Any(tracePoisonWorld.Player.Items.ContainsKey) &&
                        tracePoisonWorld.Player.Data.AsSpan(0x40C, 4).SequenceEqual(expectedData.AsSpan(0x40C, 4)),
                    "C2 Neutralize Poison did not clear and release both active type32 lists.");
            }
            CompareRecords(new ItemStore(tracePoisonWorld, image).Records, poisonTrace.GetProperty("after").GetProperty("allocations"));
        }

        JsonElement poison = root.GetProperty("traces")[46];
        JsonElement poisonSetup = poison.GetProperty("setup");
        RecoveredEpisodeTwoStartWorld unsupportedPoisonWorld = RestoreWorld(poison.GetProperty("before"));
        ushort poisonHandle = poisonSetup.GetProperty("itemHandle").GetUInt16();
        ushort unsupportedQueue = checked((ushort)(unsupportedPoisonWorld.Player.Items.Keys.Max() + 2));
        var unsupportedPoisonItems = unsupportedPoisonWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        unsupportedPoisonItems[unsupportedQueue] = TimedEffectRules.Write([new(5, 99, 0, 0, 0)], 1);
        unsupportedPoisonWorld = unsupportedPoisonWorld with
        {
            Player = unsupportedPoisonWorld.Player with { Items = unsupportedPoisonItems }
        };
        ItemStore.Put(unsupportedPoisonWorld.Player.Data, 0x40C, unsupportedQueue);
        byte[] unsupportedPoisonData = unsupportedPoisonWorld.Player.Data.ToArray();
        var unsupportedPoisonRecords = new ItemStore(unsupportedPoisonWorld, image).Records
            .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool unsupportedPoisonRefused = false;
        try { _ = new EpisodeTwoStartSession(image, unsupportedPoisonWorld, importedPartOne: false, showPartOneStory: false).Use(poisonHandle); }
        catch (NotSupportedException ex) when (ex.Message.Contains("additional effect integration", StringComparison.Ordinal)) { unsupportedPoisonRefused = true; }
        var unchangedPoisonRecords = new ItemStore(unsupportedPoisonWorld, image).Records;
        Require(unsupportedPoisonRefused && unsupportedPoisonWorld.Player.Data.AsSpan().SequenceEqual(unsupportedPoisonData) &&
                unsupportedPoisonRecords.Count == unchangedPoisonRecords.Count &&
                unsupportedPoisonRecords.All(pair => unchangedPoisonRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Neutralize Poison did not refuse an unknown timed effect before mutation.");

        RecoveredEpisodeTwoStartWorld refusedWorld = RestoreWorld(trace.GetProperty("before"));
        ushort refusedHandle = setup.GetProperty("itemHandle").GetUInt16();
        ushort refusedBag = new ItemStore(refusedWorld, image).PlayerSlot(13);
        refusedWorld.Player.Items[refusedHandle][2] ^= 1;
        byte[] refusedData = refusedWorld.Player.Data.ToArray();
        var refusedRecords = new ItemStore(refusedWorld, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { _ = new EpisodeTwoStartSession(image, refusedWorld, importedPartOne: false, showPartOneStory: false).Use(refusedHandle); }
        catch (NotSupportedException ex) when (ex.Message.Contains("C2 item use is not recovered for this item", StringComparison.Ordinal)) { refused = true; }
        var unchanged = new ItemStore(refusedWorld, image).Records;
        Require(refused && refusedBag != 0 && refusedWorld.Player.Data.AsSpan().SequenceEqual(refusedData) &&
                unchanged.Count == refusedRecords.Count && refusedRecords.All(pair => unchanged.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "Unsupported C2 item use did not refuse without changing the world.");
        Console.WriteLine("PASS C2 Identify, Remove Curse, Heal Minor Wounds, Heal Medium Wounds, Heal Major Wounds, Healing, Shield, Resist Fire/Cold/Lightning/Acid/Fear, Levitation and Teleport spell casts match native (48 seed/view traces each); Create Traps replays four native type-two level-descriptor casts over the level-two map and guards type-three/no-floor paths; Phase Door matches384 casts across seeds1–128. Also covers overdraw cancel/debit/Constitution-loss branches, Detect Objects, Detect Monsters, Detect Traps, Neutralize Poison and the Scroll of Teleport selector-6 target/cancel path; pending save/restore remains gated. Phase Door, map and detection scrolls/potions, healing and mana consumables, Neutralize Poison, Restore Attribute across 176 native-built states and stat-change potions across 88 native-built states are also covered; other unrecovered states refuse without mutation.");
    }

    static void CheckClairvoyanceTargetFixture(NeImage image, JsonElement root)
    {
        JsonElement scroll = root.GetProperty("traces").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "generated-teleport-scroll");
        JsonElement trace = root.GetProperty("traces").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "generated-teleport-scroll-target");
        JsonElement scrollSetup = scroll.GetProperty("setup");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(scroll.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        ushort handle = scrollSetup.GetProperty("itemHandle").GetUInt16();
        EpisodeTwoItemUseResult pending = session.Use(handle);
        byte[] pendingExpected = Convert.FromHexString(scroll.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(pending.Message == "Command Pending: Magic Spell..." && pending.State.Targeting == "clairvoyance" &&
                pending.State.Bag.All(item => item.Handle != handle) && session.World.Player.Data.AsSpan(0, 0x5000).SequenceEqual(pendingExpected.AsSpan(0, 0x5000)),
            "C2 Scroll of Teleport pending target differs from native item use.");
        CompareRecords(new ItemStore(session.World, image).Records, scroll.GetProperty("after").GetProperty("allocations"));
        byte[] unsaved = session.World.Player.Data.ToArray();
        bool saveRefused = false;
        try { _ = session.EncodeApplicationSave(); } catch (NotSupportedException) { saveRefused = true; }
        Require(saveRefused && session.World.Player.Data.AsSpan().SequenceEqual(unsaved),
            "C2 pending Scroll of Teleport target did not refuse saving without mutation.");

        JsonElement setup = trace.GetProperty("setup");
        Require(trace.GetProperty("nativeReturn").GetInt32() == 1 && setup.GetProperty("pendingSpell").GetInt32() == 6 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You feel clairvoyant!" &&
                setup.GetProperty("cursorPosition")[0].GetInt32() == 16 && setup.GetProperty("cursorPosition")[1].GetInt32() == 16,
            "C2 Scroll of Teleport target fixture no longer follows native selector 6 at the captured cursor.");
        foreach (string key in new[] { "targetSlice", "cursorConversionSlice", "clairvoyanceSlice", "targetEffectSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Clairvoyance {key} instruction slice changed.");
        }
        byte[] before = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
        byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        EpisodeTwoClairvoyanceRules.Reveal(before.AsSpan(0x0CF2, 0x3000), 25, 25, new(0, 0), image.Data(image.Segments[17]));
        Require(before.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)),
            "C2 Scroll of Teleport target's native selector-6 reveal differs.");
        EpisodeTwoItemUseResult completed = session.CompleteClairvoyanceTarget(0, 0);
        Require(completed.Message == "You feel clairvoyant!" && completed.State.Targeting is null &&
                session.World.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expected.AsSpan(0, 0x5000)),
            "C2 Scroll of Teleport target completion differs from the native effect, clock or pending fields.");
        CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        JsonElement cancel = root.GetProperty("traces").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "generated-teleport-scroll-cancel");
        JsonElement cancelSlice = cancel.GetProperty("setup").GetProperty("cancelSlice");
        byte[] cancelCode = image.Data(image.Segments[cancelSlice.GetProperty("segmentIndex").GetInt32()]);
        int cancelOffset = cancelSlice.GetProperty("offset").GetInt32(), cancelLength = cancelSlice.GetProperty("length").GetInt32();
        Require(cancel.GetProperty("statusCalls")[0][1].GetString() == "Command Aborted." &&
                Convert.ToHexStringLower(SHA256.HashData(cancelCode.AsSpan(cancelOffset, cancelLength))) == cancelSlice.GetProperty("sha256").GetString(),
            "C2 native Scroll of Teleport cancellation instruction or message changed.");
        RecoveredEpisodeTwoStartWorld cancelWorld = RestoreWorld(scroll.GetProperty("before"));
        var cancelSession = new EpisodeTwoStartSession(image, cancelWorld, importedPartOne: false, showPartOneStory: false);
        _ = cancelSession.Use(handle);
        EpisodeTwoItemUseResult cancelled = cancelSession.CancelClairvoyanceTarget();
        byte[] cancelExpected = Convert.FromHexString(cancel.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(cancelled.Message == "Command Aborted." && cancelled.State.Targeting is null &&
                cancelSession.World.Player.Data.AsSpan(0, 0x5000).SequenceEqual(cancelExpected.AsSpan(0, 0x5000)),
            "C2 managed Scroll of Teleport cancellation differs from native state or time.");
        CompareRecords(new ItemStore(cancelSession.World, image).Records, cancel.GetProperty("after").GetProperty("allocations"));
    }

    static void CheckDetectObjectsSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-detect-objects-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == DetectObjectsSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Detect Objects spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "objectScanSlice", "animationSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Detect Objects {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 0 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You sense objects" &&
                setup.GetProperty("spellIndex").GetInt32() == 1 && setup.GetProperty("manaCost").GetInt32() == 1 &&
                setup.GetProperty("castingTime").GetInt32() == 300 &&
                setup.GetProperty("changedCells").GetArrayLength() == 2,
            "C2 native Detect Objects spell cast changed.");

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 1);
        Require(spell.Name == "Detect Objects" && spell.ManaCost == 1 && spell.CanCast,
            "C2 learned Detect Objects is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(1);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(new[] { "You sense objects" }) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Detect Objects floor scan, visibility, mana or time differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        world.Player.Data[0x55C + 1 * 12] = 2;
        byte[] unsupportedCostData = world.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        bool unsupportedCostRefused = false;
        try { _ = unsupportedCostSession.CastSpell(1); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Detect Objects mana cost", StringComparison.Ordinal)) { unsupportedCostRefused = true; }
        var unchangedCostRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(unsupportedCostRefused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedCostRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedCostRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Detect Objects with an unknown mana cost did not refuse before mutation.");
    }

    static void CheckShieldSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-shield-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ShieldSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 3,
            "C2 Shield spell-cast fixture identity changed.");
        JsonElement traces = root.GetProperty("traces"), first = traces[0], setup = first.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice", "animationSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Shield {key} instruction slice changed.");
        }

        for (int index = 0; index < traces.GetArrayLength(); index++)
        {
            JsonElement trace = traces[index];
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 5);
            Require(spell.Name == "Shield" && spell.ManaCost == 1 && spell.CanCast,
                "C2 learned Shield is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(5);
            world = session.World;
            string expectedMessage = trace.GetProperty("statusCalls")[0][1].GetString()!;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(result.Messages.SequenceEqual(new[] { expectedMessage }), $"C2 Shield case{index} messages differ from native.");
            if (!world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)))
            {
                int offset = Enumerable.Range(0, 0x5000).First(position => world.Player.Data[position] != expectedData[position]);
                throw new InvalidDataException($"C2 Shield case{index} data{offset:x} differs from native: managed={Convert.ToHexString(world.Player.Data.AsSpan(offset, Math.Min(10, 0x5000 - offset)))} native={Convert.ToHexString(expectedData.AsSpan(offset, Math.Min(10, 0x5000 - offset)))}.");
            }
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }

        JsonElement expiry = root.GetProperty("shieldExpiry"), expirySetup = expiry.GetProperty("setup");
        Require(expiry.GetProperty("resultSha256").GetString() == "06d810a18a272d66eab785673eb15f81514693dfc2f485966c5cecd15c545edc" &&
                expiry.GetProperty("nativeReturn").GetInt32() == 1 &&
                expiry.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.ShieldExpiredMessage,
            "C2 native Shield day-rollover callback changed.");
        foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "effectSlice" })
        {
            JsonElement slice = expirySetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Shield {key} instruction slice changed.");
        }
        byte[] expiryData = Convert.FromHexString(expiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
        string? expiryMessage = null;
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(expiryData, 1, allowKnownDayEffectTick: true,
            dayEffectExpired: messageText => expiryMessage = messageText);
        byte[] expectedExpiryData = Convert.FromHexString(expiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(expiryData.AsSpan(0, 0x5000).SequenceEqual(expectedExpiryData.AsSpan(0, 0x5000)) &&
                expiryMessage == EpisodeTwoItemUseRules.ShieldExpiredMessage,
            "C2 Shield defense, callback or calendar differs from native.");

        RecoveredEpisodeTwoStartWorld altered = RestoreWorld(first.GetProperty("before"));
        altered.Player.Data[0x55C + 5 * 12] = 2;
        byte[] unsupportedCostData = altered.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(altered, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, altered, importedPartOne: false, showPartOneStory: false);
        bool refused = false;
        try { _ = unsupportedCostSession.CastSpell(5); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Shield mana cost", StringComparison.Ordinal)) { refused = true; }
        var unchangedRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(refused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Shield with an unknown learned cost did not refuse before mutation.");
    }

    static void CheckRuneOfReturnSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-rune-of-return-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == RuneOfReturnSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Rune of Return spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "runeEffectSlice", "effectSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Rune of Return {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnCastMessage,
            "C2 native Rune of Return cast result changed.");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 26);
        Require(spell.Name == "Rune of Return" && spell.ManaCost == 4 && spell.CanCast,
            "C2 learned Rune of Return is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(26);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(new[] { EpisodeTwoItemUseRules.RuneOfReturnCastMessage }) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Rune of Return cast differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        JsonElement expiry = root.GetProperty("expiry"), expirySetup = expiry.GetProperty("setup");
        Require(expiry.GetProperty("resultSha256").GetString() == "fdaeea4e0973e14b938a6f6d01b3280d3cd5c947b6a99afde18e12543dde01b9" &&
                expiry.GetProperty("nativeReturn").GetInt32() == 0 &&
                expiry.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage,
            "C2 native Rune of Return day-rollover callback changed.");
        foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "runeExpirySlice", "effectSlice" })
        {
            JsonElement slice = expirySetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Rune of Return {key} instruction slice changed.");
        }
        byte[] expiryData = Convert.FromHexString(expiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
        string? expiryMessage = null;
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(expiryData, 1, allowKnownDayEffectTick: true,
            dayEffectExpired: messageText => expiryMessage = messageText);
        byte[] expectedExpiryData = Convert.FromHexString(expiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(expiryData.AsSpan(0, 0x5000).SequenceEqual(expectedExpiryData.AsSpan(0, 0x5000)) &&
                expiryMessage == EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage,
            "C2 Rune of Return expiry state, callback or calendar differs from native.");

        JsonElement helm = root.GetProperty("helm"), helmCast = helm.GetProperty("cast"), helmExpiry = helm.GetProperty("expiry");
        JsonElement helmSetup = helmCast.GetProperty("setup"), helmExpirySetup = helmExpiry.GetProperty("setup");
        Require(helmCast.GetProperty("resultSha256").GetString() == "c89dcaa0516200793cb58634d9785ba9c5ae0243f11e5e9b5afb0591e721f311" &&
                helmCast.GetProperty("nativeReturn").GetInt32() == 1 &&
                helmCast.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnHelmMessage &&
                helmExpiry.GetProperty("resultSha256").GetString() == "7ecf31b5caf32bde4c46f2e8b3de116d207454536c6508048b85a01ea3e1ae9e" &&
                helmExpiry.GetProperty("nativeReturn").GetInt32() == 0 &&
                helmExpiry.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnHelmMessage,
            "C2 native Rune of Return Helm guard result changed.");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "runeEffectSlice", "effectSlice", "helmFactorySlice" })
        {
            JsonElement slice = helmSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Rune of Return Helm {key} instruction slice changed.");
        }
        foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "runeExpirySlice", "effectSlice" })
        {
            JsonElement slice = helmExpirySetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Rune of Return Helm expiry {key} instruction slice changed.");
        }
        RecoveredEpisodeTwoStartWorld helmWorld = RestoreWorld(helmCast.GetProperty("before"));
        var helmSession = new EpisodeTwoStartSession(image, helmWorld, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView helmSpell = helmSession.Snapshot().Spells.Single(item => item.Index == 26);
        Require(helmSpell.CanCast && new ItemStore(helmSession.World, image).Records.Values.Any(raw =>
                    raw.Length >= 2 && raw[0] == 9 && raw[1] == 8),
            "C2 carried Helm of Absorption is not exposed with a castable Rune of Return.");
        EpisodeTwoSpellCastResult helmResult = helmSession.CastSpell(26);
        helmWorld = helmSession.World;
        byte[] expectedHelmData = Convert.FromHexString(helmCast.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(helmResult.Messages.SequenceEqual(new[] { EpisodeTwoItemUseRules.RuneOfReturnHelmMessage }) &&
                helmWorld.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedHelmData.AsSpan(0, 0x5000)),
            "C2 Rune of Return cast with the Helm of Absorption differs from native.");
        CompareRecords(new ItemStore(helmWorld, image).Records, helmCast.GetProperty("after").GetProperty("allocations"));

        byte[] helmExpiryData = Convert.FromHexString(helmExpiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
        string? helmExpiryMessage = null;
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(helmExpiryData, 1, allowKnownDayEffectTick: true,
            dayEffectExpired: messageText => helmExpiryMessage = messageText, runeBlockedByHelm: true);
        byte[] expectedHelmExpiryData = Convert.FromHexString(helmExpiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(helmExpiryData.AsSpan(0, 0x5000).SequenceEqual(expectedHelmExpiryData.AsSpan(0, 0x5000)) &&
                helmExpiryMessage == EpisodeTwoItemUseRules.RuneOfReturnHelmMessage,
            "C2 Rune of Return Helm expiry state, callback or calendar differs from native.");

        JsonElement startLevels = root.GetProperty("startLevels");
        foreach (var (propertyName, label, castHash, expiryHash) in new[]
        {
            ("levelZero", "zero", "0b359824b857ebb51b162aca1019b2025968eb4f508ee99e3c60abc1ef728eaf",
                "61e5e2dde8439365d755b6e72c6e480c50f127299fb23cad6b511b6d16bc09b9"),
            ("levelOne", "one", "932311a9818958cca3f63b7ee7ee09fbb1fd6c71b0e7dc6523350f3ac627604f",
                "ea4648ab8d5920552136dd4ca743bed0f591bea98366b667be9b1eb561342b63")
        })
        {
            JsonElement startCast = startLevels.GetProperty(propertyName).GetProperty("cast");
            JsonElement startExpiry = startLevels.GetProperty(propertyName).GetProperty("expiry");
            Require(startCast.GetProperty("resultSha256").GetString() == castHash &&
                    startExpiry.GetProperty("resultSha256").GetString() == expiryHash &&
                    startCast.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnCastMessage &&
                    startExpiry.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage,
                $"C2 native Rune of Return level-{label} cast/expiry result changed.");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "runeEffectSlice", "effectSlice" })
            {
                JsonElement slice = startCast.GetProperty("setup").GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 level-{label} Rune of Return {key} instruction slice changed.");
            }
            foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "runeExpirySlice", "effectSlice" })
            {
                JsonElement slice = startExpiry.GetProperty("setup").GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 level-{label} Rune of Return {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld startWorld = RestoreWorld(startCast.GetProperty("before"));
            ushort expectedLevel = (ushort)(propertyName == "levelZero" ? 0 : 1);
            Require(BinaryPrimitives.ReadUInt16LittleEndian(startWorld.Player.Data.AsSpan(0x0096)) == expectedLevel,
                $"C2 level-{label} Rune of Return fixture has the wrong source level.");
            var startSession = new EpisodeTwoStartSession(image, startWorld, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView startSpell = startSession.Snapshot().Spells.Single(item => item.Index == 26);
            Require(startSpell.Name == "Rune of Return" && startSpell.ManaCost == 4 && startSpell.CanCast,
                $"C2 level-{label} Rune of Return is not exposed as castable.");
            EpisodeTwoSpellCastResult startResult = startSession.CastSpell(26);
            startWorld = startSession.World;
            byte[] expectedStartData = Convert.FromHexString(startCast.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(startResult.Messages.SequenceEqual(new[] { EpisodeTwoItemUseRules.RuneOfReturnCastMessage }) &&
                    startWorld.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedStartData.AsSpan(0, 0x5000)) &&
                    BinaryPrimitives.ReadUInt16LittleEndian(startWorld.Player.Data.AsSpan(0x0096)) == expectedLevel,
                $"C2 managed level-{label} Rune of Return cast differs from native.");
            CompareRecords(new ItemStore(startWorld, image).Records, startCast.GetProperty("after").GetProperty("allocations"));

            byte[] startExpiryData = Convert.FromHexString(startExpiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
            string? startExpiryMessage = null;
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(startExpiryData, 1, allowKnownDayEffectTick: true,
                dayEffectExpired: messageText => startExpiryMessage = messageText);
            byte[] expectedStartExpiryData = Convert.FromHexString(startExpiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(startExpiryData.AsSpan(0, 0x5000).SequenceEqual(expectedStartExpiryData.AsSpan(0, 0x5000)) &&
                    BinaryPrimitives.ReadUInt16LittleEndian(startExpiryData.AsSpan(0x0096)) == expectedLevel &&
                    startExpiryMessage == EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage,
                $"C2 level-{label} Rune of Return expiry state, callback or calendar differs from native.");
        }

        RecoveredEpisodeTwoStartWorld altered = RestoreWorld(trace.GetProperty("before"));
        altered.Player.Data[0x55C + 26 * 12] = 5;
        byte[] unsupportedCostData = altered.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(altered, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, altered, importedPartOne: false, showPartOneStory: false);
        bool refused = false;
        try { _ = unsupportedCostSession.CastSpell(26); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Rune of Return mana cost", StringComparison.Ordinal)) { refused = true; }
        var unchangedRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(refused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Rune of Return with an unknown learned cost did not refuse before mutation.");

        RecoveredEpisodeTwoStartWorld levelThreeWorld = RestoreWorld(trace.GetProperty("before"));
        levelThreeWorld.Player.Data[0x0096] = 3;
        byte[] levelThreeData = levelThreeWorld.Player.Data.ToArray();
        var levelThreeRecords = new ItemStore(levelThreeWorld, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var levelThreeSession = new EpisodeTwoStartSession(image, levelThreeWorld, importedPartOne: false, showPartOneStory: false);
        bool levelThreeRefused = false;
        try { _ = levelThreeSession.CastSpell(26); }
        catch (NotSupportedException ex) when (ex.Message.Contains("levels zero through two", StringComparison.Ordinal)) { levelThreeRefused = true; }
        var levelThreeAfter = new ItemStore(levelThreeSession.World, image).Records;
        Require(levelThreeRefused && levelThreeSession.World.Player.Data.AsSpan().SequenceEqual(levelThreeData) &&
                levelThreeAfter.Count == levelThreeRecords.Count && levelThreeRecords.All(pair =>
                    levelThreeAfter.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 dungeon-level Rune of Return cast did not refuse before mutation.");

        byte[] dungeonExpiryData = Convert.FromHexString(expiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
        dungeonExpiryData[0x0096] = 3;
        byte[] dungeonExpiryBefore = dungeonExpiryData.ToArray();
        bool dungeonExpiryRefused = false;
        try
        {
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(dungeonExpiryData, 1, allowKnownDayEffectTick: true,
                dayEffectExpired: _ => { });
        }
        catch (NotSupportedException ex) when (ex.Message.Contains("levels zero through two", StringComparison.Ordinal)) { dungeonExpiryRefused = true; }
        Require(dungeonExpiryRefused && dungeonExpiryData.AsSpan().SequenceEqual(dungeonExpiryBefore),
            "C2 dungeon-level Rune of Return expiry did not refuse before mutation.");
        Console.WriteLine("PASS C2 Rune of Return: native spell learning, level-zero/one/two casts, one-day RNG duration, effect list, mana/clock/RNG, day-rollover expiry, exact message, post-expiry state and carried-Helm cast/expiry guard match; dungeon levels refuse.");
    }

    static void CheckResistanceSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-resistance-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        JsonElement traces = root.GetProperty("traces");
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ResistanceSpellCastResultHash && traces.GetArrayLength() == 5,
            "C2 resistance spell-cast fixture identity changed.");
        for (int index = 0; index < traces.GetArrayLength(); index++)
        {
            JsonElement trace = traces[index], setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "resistanceEffectSlice", "resistanceCounterSlice", "timedEffectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native resistance {key} instruction slice changed.");
            }
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            int spellIndex = setup.GetProperty("spellIndex").GetInt32();
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == spellIndex);
            Require(spell.CanCast && spell.ManaCost == setup.GetProperty("manaCost").GetInt32(),
                "C2 learned resistance spell is not exposed with its native signed mana cost.");
            EpisodeTwoSpellCastResult result = session.CastSpell(spellIndex);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            string expectedMessage = trace.GetProperty("statusCalls")[0][1].GetString()!;
            Require(result.Messages.SequenceEqual(new[] { expectedMessage }) &&
                    world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
                $"C2 {spell.Name} message, resistance count, timed callback, mana or clock differs from native.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

            JsonElement expiry = trace.GetProperty("expiry"), expirySetup = expiry.GetProperty("setup");
            foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "effectSlice", "resistanceCounterSlice" })
            {
                JsonElement slice = expirySetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native resistance expiry {key} instruction slice changed.");
            }
            byte[] expiryData = Convert.FromHexString(expiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
            string? expiryMessage = null;
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(expiryData, 1, allowKnownDayEffectTick: true,
                dayEffectExpired: messageText => expiryMessage = messageText);
            byte[] expectedExpiryData = Convert.FromHexString(expiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(expiry.GetProperty("nativeReturn").GetInt32() == 1 &&
                    expiryData.AsSpan(0, 0x5000).SequenceEqual(expectedExpiryData.AsSpan(0, 0x5000)) &&
                    expiryMessage == expiry.GetProperty("statusCalls")[0][1].GetString(),
                $"C2 {spell.Name} expiry counter, timer or calendar differs from native.");
        }

        JsonElement first = traces[0]; RecoveredEpisodeTwoStartWorld altered = RestoreWorld(first.GetProperty("before"));
        ushort spellIndexToOverlap = first.GetProperty("setup").GetProperty("spellIndex").GetUInt16();
        ItemStore.Put(altered.Player.Data, 0x4A1E, 1);
        byte[] unchangedData = altered.Player.Data.ToArray();
        var originalRecords = new ItemStore(altered, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var guarded = new EpisodeTwoStartSession(image, altered, importedPartOne: false, showPartOneStory: false);
        bool refused = false;
        try { _ = guarded.CastSpell(spellIndexToOverlap); }
        catch (NotSupportedException ex) when (ex.Message.Contains("stacking and overlapping timers", StringComparison.Ordinal)) { refused = true; }
        var unchangedRecords = new ItemStore(guarded.World, image).Records;
        Require(refused && guarded.World.Player.Data.AsSpan().SequenceEqual(unchangedData) &&
                unchangedRecords.Count == originalRecords.Count && originalRecords.All(pair =>
                    unchangedRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 elemental resistance spell overlap did not refuse before mutation.");
    }

    static void CheckDetectMonstersSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-detect-monsters-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == DetectMonstersSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Detect Monsters spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Detect Monsters {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 0 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You sense monsters" &&
                setup.GetProperty("spellIndex").GetInt32() == 8 && setup.GetProperty("manaCost").GetInt32() == 3 &&
                setup.GetProperty("castingTime").GetInt32() == 300 && setup.GetProperty("duration").GetInt32() == 16,
            "C2 native Detect Monsters spell cast changed.");

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 8);
        Require(spell.Name == "Detect Monsters" && spell.ManaCost == 3 && spell.CanCast,
            "C2 learned Detect Monsters is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(8);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(new[] { "You sense monsters" }) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Detect Monsters counter, expiry or time differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        world.Player.Data[0x55C + 8 * 12] = 2;
        byte[] unsupportedCostData = world.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        bool unsupportedCostRefused = false;
        try { _ = unsupportedCostSession.CastSpell(8); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Detect Monsters mana cost", StringComparison.Ordinal)) { unsupportedCostRefused = true; }
        var unchangedCostRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(unsupportedCostRefused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedCostRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedCostRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Detect Monsters with an unknown mana cost did not refuse before mutation.");
    }

    static void CheckDetectTrapsSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-detect-traps-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == DetectTrapsSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Detect Traps spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "trapScanSlice", "animationSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Detect Traps {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 0 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You sense traps" &&
                setup.GetProperty("spellIndex").GetInt32() == 9 && setup.GetProperty("manaCost").GetInt32() == 3 &&
                setup.GetProperty("castingTime").GetInt32() == 300,
            "C2 native Detect Traps spell cast changed.");

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 9);
        Require(spell.Name == "Detect Traps" && spell.ManaCost == 3 && spell.CanCast,
            "C2 learned Detect Traps is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(9);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(new[] { "You sense traps" }) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Detect Traps map, visibility, mana, time or RNG differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        world.Player.Data[0x55C + 9 * 12] = 4;
        byte[] unsupportedCostData = world.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        bool unsupportedCostRefused = false;
        try { _ = unsupportedCostSession.CastSpell(9); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Detect Traps mana cost", StringComparison.Ordinal)) { unsupportedCostRefused = true; }
        var unchangedCostRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(unsupportedCostRefused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedCostRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedCostRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Detect Traps with an unknown mana cost did not refuse before mutation.");
    }

    static void CheckNeutralizePoisonSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-neutralize-poison-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == NeutralizePoisonSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Neutralize Poison spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice", "queueRemovalSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Neutralize Poison {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.NeutralizePoisonMessage &&
                setup.GetProperty("spellIndex").GetInt32() == 12 && setup.GetProperty("manaCost").GetInt32() == 4 &&
                setup.GetProperty("castingTime").GetInt32() == 50,
            "C2 native Neutralize Poison spell cast changed.");

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 12);
        Require(spell.Name == "Neutralize Poison" && spell.ManaCost == 4 && spell.CanCast,
            "C2 learned Neutralize Poison is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(12);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        byte[] data = world.Player.Data;
        Require(result.Messages.SequenceEqual(new[] { EpisodeTwoItemUseRules.NeutralizePoisonMessage }),
            "C2 managed Neutralize Poison message differs from native.");
        Require(data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Neutralize Poison player data differs from native.");
        Require(ItemStore.Word(data, 0x40C) == 0 && ItemStore.Word(data, 0x40E) == 0,
            "C2 managed Neutralize Poison did not clear both queue pointers.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        world.Player.Data[0x55C + 12 * 12] = 5;
        byte[] unsupportedCostData = world.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        bool unsupportedCostRefused = false;
        try { _ = unsupportedCostSession.CastSpell(12); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Neutralize Poison mana cost", StringComparison.Ordinal)) { unsupportedCostRefused = true; }
        var unchangedCostRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(unsupportedCostRefused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedCostRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedCostRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Neutralize Poison with an unknown mana cost did not refuse before mutation.");
    }

    static void CheckRestoreAttributeFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-restore-attributes-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == RestoreAttributeResultHash && root.GetProperty("traces").GetArrayLength() == 176,
            "C2 Restore Attribute native fixture identity changed.");
        string[] messages = ["You feel stronger!", "You feel smarter!", "You feel hardier!", "You feel nimbler!"];
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            int attribute = setup.GetProperty("attribute").GetInt32();
            JsonElement statusCalls = trace.GetProperty("statusCalls");
            string[] expectedMessages = statusCalls.EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            string[] criticalMessages = ["Your Strength is critically low!", "Your Intelligence is critically low!",
                "Your Constitution is critically low!", "Your Dexterity is critically low!"];
            int penaltyCount = (setup.GetProperty("modifier4").GetInt32() < 0 ? 1 : 0) +
                (setup.GetProperty("modifier2").GetInt32() < 0 ? 1 : 0);
            Require(expectedMessages.Count(message => message == messages[attribute]) == penaltyCount &&
                    expectedMessages.All(message => message == messages[attribute] || message == criticalMessages[attribute]) &&
                    setup.GetProperty("factorySubtype").GetInt32() == attribute + 23 &&
                    EpisodeTwoItemUseRules.TryReadRestoreAttributePotion(
                        Convert.FromHexString(trace.GetProperty("before").GetProperty("allocations").EnumerateArray()
                            .Single(item => item.GetProperty("handle").GetUInt16() == setup.GetProperty("itemHandle").GetUInt16())
                            .GetProperty("hex").GetString()!), out int factoryAttribute) && factoryAttribute == attribute,
                $"C2 native Restore Attribute subtype {setup.GetProperty("factorySubtype")} changed.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "attributeSlice", "derivedSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Restore Attribute {key} instruction slice changed.");
            }
            RunRestoreAttributeTrace(image, trace, expectedMessages, attribute);
        }
    }

    static void RunRestoreAttributeTrace(NeImage image, JsonElement trace, string[] messages, int attribute)
    {
        JsonElement setup = trace.GetProperty("setup");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        ushort handle = setup.GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(session.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
            $"C2 captured Restore Attribute potion {setup.GetProperty("factorySubtype")} is not exposed for use.");
        EpisodeTwoItemUseResult result = session.Use(handle);
        world = session.World;
        byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(messages) && result.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)) &&
                world.Player.Data.AsSpan(0x3D7C, 4).SequenceEqual(expected.AsSpan(0x3D7C, 4)) &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expected.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4DEE, 20).SequenceEqual(expected.AsSpan(0x4DEE, 20)) &&
                world.Player.Data.AsSpan(0x4E02, 8).SequenceEqual(expected.AsSpan(0x4E02, 8)) &&
                world.Player.Data.AsSpan(0x4E14, 2).SequenceEqual(expected.AsSpan(0x4E14, 2)) &&
                world.Player.Data.AsSpan(0x4E16, 2).SequenceEqual(expected.AsSpan(0x4E16, 2)) &&
                world.Player.Data.AsSpan(0x4E18, 2).SequenceEqual(expected.AsSpan(0x4E18, 2)) &&
                (attribute != 0 || world.Player.Data.AsSpan(0x4E1E, 2).SequenceEqual(expected.AsSpan(0x4E1E, 2))),
            $"C2 managed Restore Attribute {setup.GetProperty("factorySubtype")} differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        RecoveredEpisodeTwoStartWorld unsupportedWorld = RestoreWorld(trace.GetProperty("before"));
        unsupportedWorld.Player.Data[0x4DF6 + attribute] = 0xFC;
        byte[] unsupportedData = unsupportedWorld.Player.Data.ToArray();
        var unsupportedRecords = new ItemStore(unsupportedWorld, image).Records
            .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { _ = new EpisodeTwoStartSession(image, unsupportedWorld, importedPartOne: false, showPartOneStory: false).Use(handle); }
        catch (NotSupportedException ex) when (ex.Message.Contains("captured modifier values", StringComparison.Ordinal)) { refused = true; }
        var unchanged = new ItemStore(unsupportedWorld, image).Records;
        Require(refused && unsupportedWorld.Player.Data.AsSpan().SequenceEqual(unsupportedData) &&
                unchanged.Count == unsupportedRecords.Count && unsupportedRecords.All(pair =>
                    unchanged.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Restore Attribute did not refuse an unrecovered modifier state before mutation.");
    }

    static void CheckStatChangePotionFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-stat-change-potions-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == StatChangePotionResultHash && root.GetProperty("traces").GetArrayLength() == 88,
            "C2 stat-change potion native fixture identity changed.");
        string[] positive = ["You feel stronger!", "You feel smarter!", "You feel hardier!", "You feel nimbler!"];
        string[] negative = ["You feel weaker!", "You feel stupider!", "You feel frailer!", "You feel clumsier!"];
        string[] critical = ["Your Strength is critically low!", "Your Intelligence is critically low!",
            "Your Constitution is critically low!", "Your Dexterity is critically low!"];
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            int subtype = setup.GetProperty("factorySubtype").GetInt32();
            int attribute = setup.GetProperty("attribute").GetInt32();
            bool increase = subtype >= 38;
            JsonElement statusCalls = trace.GetProperty("statusCalls");
            string[] expectedMessages = statusCalls.EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            Require(subtype is >= 34 and <= 41 && attribute == (subtype - 34) % 4 &&
                    expectedMessages[0] == (increase ? positive[attribute] : negative[attribute]) &&
                    expectedMessages.Skip(1).All(message => message == critical[attribute]) && expectedMessages.Length <= 2 &&
                    EpisodeTwoItemUseRules.TryReadAttributeChangePotion(
                        Convert.FromHexString(trace.GetProperty("before").GetProperty("allocations").EnumerateArray()
                            .Single(item => item.GetProperty("handle").GetUInt16() == setup.GetProperty("itemHandle").GetUInt16())
                            .GetProperty("hex").GetString()!), out int factoryAttribute, out bool factoryIncrease) &&
                    factoryAttribute == attribute && factoryIncrease == increase,
                $"C2 native stat-change potion subtype {subtype} changed.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "attributeSlice", "derivedSlice", "strengthCapacitySlice", "loadSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 stat-change potion {key} instruction slice changed.");
            }
            RunStatChangePotionTrace(image, trace, expectedMessages, attribute, increase);
        }
    }

    static void CheckSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == SpellCastResultHash && root.GetProperty("traces").GetArrayLength() == 5,
            "C2 spell-cast fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native spell-cast {key} instruction slice changed.");
            }
            Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    trace.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                "C2 native Heal Minor Wounds cast result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 0);
            Require(spell.Name == "Heal Minor Wounds" && spell.ManaCost == 1 && spell.CanCast,
                "C2 learned Heal Minor Wounds is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(0);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            byte[] data = world.Player.Data;
            Require(result.Messages.SequenceEqual(new[] { "You feel healthier!" }) &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    data.AsSpan(0x4E02, 8).SequenceEqual(expectedData.AsSpan(0x4E02, 8)) &&
                    data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)) &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)),
                $"C2 managed Heal Minor Wounds cast differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        RequireHealingRefusal(image, root.GetProperty("traces")[0], 0);

        JsonElement first = root.GetProperty("traces")[0];
        foreach ((int index, int mutationOffset, byte[] mutation, string message) in new[]
        {
            (1, -1, Array.Empty<byte>(), "unsupported spell"),
            (0, 0x55C, new byte[] { 0xFF }, "unlearned spell"),
            (0, 0x4E06, new byte[] { 0, 0 }, "insufficient mana"),
            (0, 0x4E02, new byte[] { 0xFF, 0xFF }, "invalid healing health"),
            (0, 0x55E, new byte[] { 51, 0 }, "unsupported casting time"),
            (0, 0x4FCE, new byte[] { 4 }, "dead player")
        })
        {
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(first.GetProperty("before"));
            if (mutationOffset >= 0) mutation.CopyTo(world.Player.Data, mutationOffset);
            byte[] data = world.Player.Data.ToArray();
            var records = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            if (message == "insufficient mana")
                Require(session.Snapshot().Spells.Single(spell => spell.Index == 0).CanCast,
                    "C2 Heal Minor Wounds is not offered for native overdraw confirmation.");
            else if (message == "invalid healing health")
                Require(!session.Snapshot().Spells.Single(spell => spell.Index == 0).CanCast,
                    "C2 Heal Minor Wounds remained available with invalid health.");
            bool refused = false;
            try { _ = session.CastSpell(index); }
            catch (NotSupportedException) { refused = true; }
            catch (ArgumentException) { refused = true; }
            var after = session.World;
            Require(refused && after.Player.Data.AsSpan().SequenceEqual(data) && after.Player.Items.Count == records.Count &&
                    records.All(pair => after.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                $"C2 {message} did not refuse before mutation.");
        }
    }

    static void CheckClairvoyanceSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-clairvoyance-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ClairvoyanceSpellResultHash && root.GetProperty("traces").GetArrayLength() == 4,
            "C2 Clairvoyance fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "inputDispatcherSlice", "clairvoyanceEffectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Clairvoyance {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(6);
            JsonElement before = trace.GetProperty("before");
            byte[] expectedPending = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
            byte[] actualPending = session.World.Player.Data;
            Require(started.Messages.SequenceEqual(trace.GetProperty("startMessages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    setup.GetProperty("manaCost").GetInt32() == 4 && setup.GetProperty("castingTime").GetInt32() == 300 &&
                    started.State.Targeting == "clairvoyance-spell" && started.State.Spells.Single(spell => spell.Index == 6) is { Name: "Clairvoyance", ManaCost: 4 } &&
                    actualPending.AsSpan(0x0098, 2).SequenceEqual(expectedPending.AsSpan(0x0098, 2)) &&
                    actualPending.AsSpan(0x0238, 6).SequenceEqual(expectedPending.AsSpan(0x0238, 6)) &&
                    actualPending.AsSpan(0x074E, 2).SequenceEqual(expectedPending.AsSpan(0x074E, 2)) &&
                    actualPending.AsSpan(0x4E06, 2).SequenceEqual(expectedPending.AsSpan(0x4E06, 2)) &&
                    actualPending.AsSpan(0x3D0A, 4).SequenceEqual(expectedPending.AsSpan(0x3D0A, 4)) &&
                    actualPending.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedPending.AsSpan(0x0CF2, 0x3000)),
                $"C2 Clairvoyance pending state differs from native at {trace.GetProperty("name").GetString()}: targeting={started.State.Targeting}, mana={Convert.ToHexString(actualPending.AsSpan(0x4E06, 2))}/{Convert.ToHexString(expectedPending.AsSpan(0x4E06, 2))}, clock={Convert.ToHexString(actualPending.AsSpan(0x3D0A, 4))}/{Convert.ToHexString(expectedPending.AsSpan(0x3D0A, 4))}, target={Convert.ToHexString(actualPending.AsSpan(0x074E, 2))}/{Convert.ToHexString(expectedPending.AsSpan(0x074E, 2))}, control={Convert.ToHexString(actualPending.AsSpan(0x0098, 2))}/{Convert.ToHexString(expectedPending.AsSpan(0x0098, 2))}, action={Convert.ToHexString(actualPending.AsSpan(0x0238, 6))}/{Convert.ToHexString(expectedPending.AsSpan(0x0238, 6))}, map={actualPending.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedPending.AsSpan(0x0CF2, 0x3000))}, messages={string.Join("|", started.Messages)}.");
            CompareRecords(new ItemStore(session.World, image).Records, before.GetProperty("allocations"));

            if (trace.GetProperty("invalid").ValueKind != JsonValueKind.Null)
            {
                byte[] unchanged = session.World.Player.Data.ToArray();
                bool refused = false;
                try { _ = session.CompleteClairvoyanceTarget(initial.Width, 0); }
                catch (ArgumentOutOfRangeException) { refused = true; }
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "clairvoyance-spell",
                    "C2 Clairvoyance invalid target did not preserve its pending cast.");
            }

            EpisodeTwoItemUseResult completed;
            if (trace.GetProperty("canceled").GetBoolean()) completed = session.CancelClairvoyanceTarget();
            else
            {
                JsonElement target = setup.GetProperty("target");
                completed = session.CompleteClairvoyanceTarget(target[0].GetInt32(), target[1].GetInt32());
            }
            byte[] actual = session.World.Player.Data;
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(completed.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    completed.State.Targeting is null && actual.AsSpan(0x0098, 2).SequenceEqual(expected.AsSpan(0x0098, 2)) &&
                    actual.AsSpan(0x0238, 6).SequenceEqual(expected.AsSpan(0x0238, 6)) &&
                    actual.AsSpan(0x074E, 2).SequenceEqual(expected.AsSpan(0x074E, 2)) &&
                    actual.AsSpan(0x4E06, 2).SequenceEqual(expected.AsSpan(0x4E06, 2)) &&
                    actual.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)) &&
                    actual.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)),
                $"C2 Clairvoyance target result differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
    }

    static void CheckLightSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-light-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == LightSpellResultHash && root.GetProperty("traces").GetArrayLength() == 4,
            "C2 Light fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "inputDispatcherSlice", "lightEffectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Light {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(2);
            byte[] pending = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
            Require(started.Messages.SequenceEqual(trace.GetProperty("startMessages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    started.State.Targeting == "light" && started.State.Spells.Single(spell => spell.Index == 2) is { Name: "Light", ManaCost: 1 } &&
                    session.World.Player.Data.AsSpan(0x0098, 2).SequenceEqual(pending.AsSpan(0x0098, 2)) &&
                    session.World.Player.Data.AsSpan(0x0238, 6).SequenceEqual(pending.AsSpan(0x0238, 6)) &&
                    session.World.Player.Data[0x4FCE] == pending[0x4FCE] &&
                    session.World.Player.Data.AsSpan(0x4E06, 2).SequenceEqual(pending.AsSpan(0x4E06, 2)) &&
                    session.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(pending.AsSpan(0x0CF2, 0x3000)),
                $"C2 Light pending state differs from native at {trace.GetProperty("name").GetString()}.");

            if (trace.GetProperty("invalid").ValueKind != JsonValueKind.Null)
            {
                byte[] unchanged = session.World.Player.Data.ToArray();
                bool refused = false;
                try { _ = session.CompleteLightTarget(initial.Width, 0); }
                catch (ArgumentOutOfRangeException) { refused = true; }
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "light",
                    "C2 Light invalid target did not preserve its pending cast.");
            }

            EpisodeTwoSpellCastResult completed;
            if (trace.GetProperty("canceled").GetBoolean())
                completed = session.CancelLightTarget();
            else
            {
                JsonElement target = setup.GetProperty("target");
                completed = session.CompleteLightTarget(target[0].GetInt32(), target[1].GetInt32());
            }
            byte[] actual = session.World.Player.Data;
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(completed.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    completed.State.Targeting is null && actual.AsSpan(0x0098, 2).SequenceEqual(expected.AsSpan(0x0098, 2)) &&
                    actual.AsSpan(0x0238, 6).SequenceEqual(expected.AsSpan(0x0238, 6)) &&
                    actual.AsSpan(0x4E06, 2).SequenceEqual(expected.AsSpan(0x4E06, 2)) &&
                    actual.AsSpan(0x4D58, 8).SequenceEqual(expected.AsSpan(0x4D58, 8)) &&
                    actual.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)) &&
                    actual.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)),
                $"C2 Light target result differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
    }

    static void CheckProjectileBoltSpellFixture(NeImage image, string fixtureName, string resultHash,
        int spellIndex, int manaCost, ushort damageType, ushort damageAmount, string spellName, string targeting)
    {
        bool coldBall = spellIndex == 13;
        bool fireball = spellIndex == 28;
        bool ballLightning = spellIndex == 29;
        bool sleepMonster = spellIndex == 23;
        bool slowMonster = spellIndex == 24;
        bool hasteMonster = spellIndex == 33;
        bool teleportAway = spellIndex == 34;
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", fixtureName));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == resultHash &&
                root.GetProperty("traces").GetArrayLength() == (teleportAway ? 5 : coldBall || fireball || ballLightning ? 3 : 2),
            $"C2 {spellName} fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            var sliceKeys = new List<string> { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "inputDispatcherSlice",
                sleepMonster ? "sleepEffectSlice" : slowMonster ? "slowEffectSlice" : hasteMonster ? "hasteEffectSlice" : teleportAway ? "teleportAwaySlice" : "projectileEffectSlice" };
            if (teleportAway) sliceKeys.AddRange(["destinationSlice", "relocationSlice", "candidateSlice", "distanceSlice"]);
            foreach (string key in sliceKeys)
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 {spellName} {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(spellIndex);
            JsonElement before = trace.GetProperty("before");
            byte[] expectedPending = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
            if (teleportAway)
                Require(BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(trace.GetProperty("initial").GetProperty("dataSegment").GetString()!).AsSpan(0x4FCA)) ==
                        setup.GetProperty("randomSeed").GetUInt32(), "C2 Teleport Away native seed differs from initial state.");
            EpisodeTwoSpellView selected = started.State.Spells.Single(spell => spell.Index == spellIndex);
            Require(setup.GetProperty("manaCost").GetInt32() == manaCost && setup.GetProperty("castingTime").GetInt32() == 50 &&
                    started.State.Targeting == targeting && selected.CanCast &&
                    selected.Name == spellName && selected.ManaCost == manaCost &&
                    session.World.Player.Data.AsSpan(0x0098, 2).SequenceEqual(expectedPending.AsSpan(0x0098, 2)) &&
                    session.World.Player.Data.AsSpan(0x0238, 6).SequenceEqual(expectedPending.AsSpan(0x0238, 6)) &&
                    session.World.Player.Data.AsSpan(0x074E, 2).SequenceEqual(expectedPending.AsSpan(0x074E, 2)) &&
                    session.World.Player.Data.AsSpan(0x4E06, 2).SequenceEqual(expectedPending.AsSpan(0x4E06, 2)),
                $"C2 {spellName} pending target differs from native.");
            JsonElement expected = trace.GetProperty("after");
            EpisodeTwoSpellCastResult result;
            if (trace.TryGetProperty("canceled", out JsonElement canceled) && canceled.GetBoolean())
                result = session.CancelMagicArrowTarget();
            else
            {
                if (sleepMonster || slowMonster || hasteMonster || teleportAway)
                    Require(trace.GetProperty("damageCalls").GetArrayLength() == 0, $"C2 {spellName} unexpectedly called creature damage.");
                else
                    Require(trace.GetProperty("damageCalls").EnumerateArray().Single().EnumerateArray().Select(value => value.GetUInt16())
                            .SequenceEqual(new[] { (ushort)0, (ushort)1, damageType, damageAmount }), $"C2 {spellName} native damage arguments changed.");
                byte[] pending = session.World.Player.Data.ToArray();
                bool refused = false;
                try { _ = session.CompleteMagicArrowTarget(0, 0); }
                catch (NotSupportedException exception) when ((coldBall || fireball || ballLightning)
                    ? exception.Message.Contains("captured level-two Huge Ogre blast", StringComparison.Ordinal)
                    : sleepMonster || slowMonster || hasteMonster || teleportAway
                        ? exception.Message.Contains("captured level-two Huge Ogre", StringComparison.Ordinal)
                        : exception.Message.Contains("captured adjacent Huge Ogre", StringComparison.Ordinal)) { refused = true; }
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(pending) && session.Snapshot().Targeting == targeting,
                    $"C2 {spellName} unsupported target did not refuse without mutation.");
                result = session.CompleteMagicArrowTarget(setup.GetProperty("target")[0].GetInt32(), setup.GetProperty("target")[1].GetInt32());
            }
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            int mismatch = Enumerable.Range(0, 0x5000).FirstOrDefault(index => session.World.Player.Data[index] != expectedData[index], -1);
            Require(result.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    result.State.Targeting is null && mismatch < 0,
                $"C2 {spellName} result differs from native, first data mismatch {mismatch}.");
            CompareRecords(new ItemStore(session.World, image).Records, expected.GetProperty("allocations"));
        }
        Console.WriteLine(ballLightning
            ? "PASS C2 Ball Lightning: native Huge Ogre hit, player splash, pursuit/retaliation and Escape cancellation; other targets refuse atomically."
            : fireball
            ? "PASS C2 Fireball: native Huge Ogre hit, player splash, pursuit/retaliation and Escape cancellation; other targets refuse atomically."
            : slowMonster
            ? "PASS C2 Slow Monster: native Ogre speed status, type-0x8d local effect, pursuit and Escape cancellation; other targets refuse atomically."
            : hasteMonster
            ? "PASS C2 Haste Monster: native Ogre speed status, type-0x8e local effect, double turn and Escape cancellation; other targets refuse atomically."
            : teleportAway
            ? "PASS C2 Teleport Away: native Ogre relocation, clock/RNG, and Escape cancellation; other targets refuse atomically."
            : coldBall
            ? "PASS C2 Cold Ball: native cold hit, player splash, Ogre pursuit/retaliation and Escape cancellation; other targets refuse atomically."
            : sleepMonster
                ? "PASS C2 Sleep Monster: native Ogre sleep flag, local effect, elapsed actor clocks and Escape cancellation; other targets refuse atomically."
            : $"PASS C2 {spellName}: native learned/cast, adjacent Huge Ogre hit/retaliation and Escape cancellation; other targets refuse atomically.");
    }

    static void CheckCloneMonsterSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-clone-monster-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == CloneMonsterSpellResultHash && root.GetProperty("traces").GetArrayLength() == 5,
            "C2 Clone Monster fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "cloneSlice", "creationSlice", "candidateSlice", "candidateOffsetSlice", "wakeSlice", "inputDispatcherSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Clone Monster {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(35);
            JsonElement before = trace.GetProperty("before");
            byte[] expectedPending = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
            byte[] actualPending = session.World.Player.Data;
            Require(started.State.Targeting == "clone-monster" && started.State.Spells.Single(spell => spell.Index == 35) is { Name: "Clone Monster", ManaCost: 9, CanCast: true } &&
                    actualPending.AsSpan(0x0098, 2).SequenceEqual(expectedPending.AsSpan(0x0098, 2)) &&
                    actualPending.AsSpan(0x0238, 6).SequenceEqual(expectedPending.AsSpan(0x0238, 6)) &&
                    actualPending.AsSpan(0x074E, 2).SequenceEqual(expectedPending.AsSpan(0x074E, 2)) &&
                    actualPending.AsSpan(0x4E06, 2).SequenceEqual(expectedPending.AsSpan(0x4E06, 2)),
                "C2 Clone Monster pending target differs from native.");

            EpisodeTwoSpellCastResult result;
            if (trace.GetProperty("canceled").GetBoolean()) result = session.CancelMagicArrowTarget();
            else
            {
                byte[] unchanged = actualPending.ToArray();
                bool refused = false;
                try { _ = session.CompleteMagicArrowTarget(0, 0); }
                catch (NotSupportedException exception) when (exception.Message.Contains("captured level-two Huge Ogre", StringComparison.Ordinal)) { refused = true; }
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "clone-monster",
                    "C2 Clone Monster unsupported target did not refuse without mutation.");
                result = session.CompleteMagicArrowTarget(setup.GetProperty("target")[0].GetInt32(), setup.GetProperty("target")[1].GetInt32());
            }
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            int mismatch = Enumerable.Range(0, 0x5000).FirstOrDefault(index => session.World.Player.Data[index] != expected[index], -1);
            Require(result.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    result.State.Targeting is null && mismatch < 0,
                $"C2 Clone Monster result differs from native, first data mismatch {mismatch}.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        Console.WriteLine("PASS C2 Clone Monster: native Ogre wake, adjacent copy creation, heap/map allocation, pursuit clock and Escape; other targets refuse atomically.");
    }

    static void CheckTransmogrifyMonsterSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-transmogrify-monster-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == TransmogrifyMonsterSpellResultHash &&
                root.GetProperty("traces").GetArrayLength() == 6,
            "C2 Transmogrify Monster fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "transmogrifySlice", "selectionSlice", "creationSlice", "wakeSlice", "inputDispatcherSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Transmogrify Monster {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(31);
            JsonElement before = trace.GetProperty("before");
            byte[] expectedPending = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
            byte[] actualPending = session.World.Player.Data;
            Require(started.Messages.SequenceEqual(trace.GetProperty("startMessages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    started.State.Targeting == "transmogrify-monster" &&
                    started.State.Spells.Single(spell => spell.Index == 31) is { Name: "Transmogrify Monster", ManaCost: 9, CanCast: true } &&
                    actualPending.AsSpan(0x0098, 2).SequenceEqual(expectedPending.AsSpan(0x0098, 2)) &&
                    actualPending.AsSpan(0x0238, 6).SequenceEqual(expectedPending.AsSpan(0x0238, 6)) &&
                    actualPending.AsSpan(0x074E, 2).SequenceEqual(expectedPending.AsSpan(0x074E, 2)) &&
                    actualPending.AsSpan(0x4E06, 2).SequenceEqual(expectedPending.AsSpan(0x4E06, 2)) &&
                    actualPending.AsSpan(0x3D0A, 4).SequenceEqual(expectedPending.AsSpan(0x3D0A, 4)),
                $"C2 Transmogrify Monster pending target differs from native at seed {setup.GetProperty("randomSeed").GetUInt32():x8}.");
            CompareRecords(new ItemStore(session.World, image).Records, before.GetProperty("allocations"));

            var lowMana = new EpisodeTwoStartSession(image, RestoreWorld(trace.GetProperty("initial")), importedPartOne: false, showPartOneStory: false);
            BinaryPrimitives.WriteInt16LittleEndian(lowMana.World.Player.Data.AsSpan(0x4E06), 5);
            byte[] lowManaBefore = lowMana.World.Player.Data.ToArray();
            bool lowManaRefused = false;
            try { _ = lowMana.CastSpell(31, continueOverdraw: true); }
            catch (NotSupportedException exception) when (exception.Message.Contains("low-mana overdraw", StringComparison.Ordinal)) { lowManaRefused = true; }
            Require(lowManaRefused && lowMana.World.Player.Data.AsSpan().SequenceEqual(lowManaBefore) && lowMana.Snapshot().Targeting is null,
                "C2 Transmogrify Monster low-mana overdraw did not refuse without mutation.");

            byte[] unchanged = actualPending.ToArray();
            bool refused = false;
            try { _ = session.CompleteMagicArrowTarget(0, 0); }
            catch (NotSupportedException exception) when (exception.Message.Contains("captured level-two Huge Ogre", StringComparison.Ordinal)) { refused = true; }
            Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "transmogrify-monster",
                "C2 Transmogrify Monster unsupported target did not refuse without mutation.");

            BinaryPrimitives.WriteUInt32LittleEndian(session.World.Player.Data.AsSpan(0x4FCA), 0);
            bool speciesRefused = false;
            try { _ = session.CompleteMagicArrowTarget(setup.GetProperty("target")[0].GetInt32(), setup.GetProperty("target")[1].GetInt32()); }
            catch (NotSupportedException exception) when (exception.Message.Contains("uncaptured replacement species", StringComparison.Ordinal)) { speciesRefused = true; }
            BinaryPrimitives.WriteUInt32LittleEndian(session.World.Player.Data.AsSpan(0x4FCA), setup.GetProperty("randomSeed").GetUInt32());
            Require(speciesRefused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "transmogrify-monster",
                "C2 Transmogrify Monster unsupported species did not refuse without mutation.");

            EpisodeTwoSpellCastResult result = session.CompleteMagicArrowTarget(setup.GetProperty("target")[0].GetInt32(), setup.GetProperty("target")[1].GetInt32());
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            int mismatch = Enumerable.Range(0, 0x5000).FirstOrDefault(index => session.World.Player.Data[index] != expected[index], -1);
            Require(result.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    result.State.Targeting is null && mismatch < 0,
                $"C2 Transmogrify Monster result differs from native at seed {setup.GetProperty("randomSeed").GetUInt32():x8}, first data mismatch {mismatch}.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        Console.WriteLine("PASS C2 Transmogrify Monster: native four-cell target, random species selection, health carry-over, map-object retargeting, scheduler list/replacement clock and six native seeds; other targets and species refuse atomically.");
    }

    static void CheckMagicArrowSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-magic-arrow-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == MagicArrowSpellResultHash && root.GetProperty("traces").GetArrayLength() == 7,
            "C2 Magic Arrow fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            JsonElement damageCalls = trace.GetProperty("damageCalls");
            if (trace.GetProperty("name").GetString() == "adjacent-huge-ogre")
                Require(damageCalls.GetArrayLength() == 1 && damageCalls[0].EnumerateArray().Select(value => value.GetUInt16())
                        .SequenceEqual(new ushort[] { 0, 1, 19, 6 }),
                    "C2 Magic Arrow native damage call arguments differ from type19/damage6.");
            else Require(damageCalls.GetArrayLength() == 0, "C2 non-creature Magic Arrow target unexpectedly called creature damage.");
            foreach (string key in new[] { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "inputDispatcherSlice", "magicArrowEffectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Magic Arrow {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(3);
            JsonElement before = trace.GetProperty("before");
            byte[] expectedPending = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
            byte[] actualPending = session.World.Player.Data;
            Require(setup.GetProperty("manaCost").GetInt32() == 1 && setup.GetProperty("castingTime").GetInt32() == 50 &&
                    started.Messages.SequenceEqual(trace.GetProperty("startMessages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    started.State.Targeting == "magic-arrow" && started.State.Spells.Single(spell => spell.Index == 3) is { Name: "Magic Arrow", ManaCost: 1, CanCast: true } &&
                    actualPending.AsSpan(0x0098, 2).SequenceEqual(expectedPending.AsSpan(0x0098, 2)) &&
                    actualPending.AsSpan(0x0238, 6).SequenceEqual(expectedPending.AsSpan(0x0238, 6)) &&
                    actualPending.AsSpan(0x074E, 2).SequenceEqual(expectedPending.AsSpan(0x074E, 2)) &&
                    actualPending.AsSpan(0x4E06, 2).SequenceEqual(expectedPending.AsSpan(0x4E06, 2)) &&
                    actualPending.AsSpan(0x3D0A, 4).SequenceEqual(expectedPending.AsSpan(0x3D0A, 4)) &&
                    actualPending.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedPending.AsSpan(0x0CF2, 0x3000)),
                $"C2 Magic Arrow pending state differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(session.World, image).Records, before.GetProperty("allocations"));

            if (trace.GetProperty("invalid").ValueKind != JsonValueKind.Null)
            {
                byte[] unchanged = actualPending.ToArray();
                bool invalidRefused = false;
                try { _ = session.CompleteMagicArrowTarget(initial.Width, 0); }
                catch (ArgumentOutOfRangeException) { invalidRefused = true; }
                Require(invalidRefused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "magic-arrow",
                    "C2 Magic Arrow invalid target changed its pending cast.");
            }

            if (!trace.GetProperty("canceled").GetBoolean())
            {
                byte[] unchanged = actualPending.ToArray();
                JsonElement target = setup.GetProperty("mapTarget");
                try
                {
                    EpisodeTwoSpellCastResult completed = session.CompleteMagicArrowTarget(target[0].GetInt32(), target[1].GetInt32());
                    byte[] expectedTarget = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
                    string[] expectedMessages = trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!).ToArray();
                    int mismatch = Enumerable.Range(0, 0x5000).FirstOrDefault(index => session.World.Player.Data[index] != expectedTarget[index], -1);
                    Require(completed.Messages.SequenceEqual(expectedMessages) && completed.State.Targeting is null &&
                            mismatch < 0,
                        $"C2 Magic Arrow target result differs from native at {trace.GetProperty("name").GetString()}: messages {string.Join("|", completed.Messages)} vs {string.Join("|", expectedMessages)}, first data mismatch {mismatch}.");
                    CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
                }
                catch (NotSupportedException ex)
                {
                    string name = trace.GetProperty("name").GetString()!;
                    bool expectedRefusal = name == "adjacent-huge-ogre"
                        ? ex.Message.Contains("creature-target", StringComparison.Ordinal)
                        : ex.Message.Contains("inactive, non-waking", StringComparison.Ordinal);
                    var actualRecords = new ItemStore(session.World, image).Records;
                    JsonElement beforeRecords = before.GetProperty("allocations");
                    bool recordsUnchanged = actualRecords.Count == beforeRecords.GetArrayLength() && beforeRecords.EnumerateArray().All(record =>
                    {
                        ushort handle = record.GetProperty("handle").GetUInt16();
                        return actualRecords.TryGetValue(handle, out byte[]? raw) && raw.SequenceEqual(Convert.FromHexString(record.GetProperty("hex").GetString()!));
                    });
                    Require(expectedRefusal && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) &&
                            session.Snapshot().Targeting == "magic-arrow" && recordsUnchanged,
                        $"C2 Magic Arrow target at {name} unexpectedly refused or mutated state: {ex.Message}");
                }
                continue;
            }

            EpisodeTwoSpellCastResult canceled = session.CancelMagicArrowTarget();
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            byte[] actual = session.World.Player.Data;
            Require(canceled.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    canceled.State.Targeting is null && actual.AsSpan(0x0098, 2).SequenceEqual(expected.AsSpan(0x0098, 2)) &&
                    actual.AsSpan(0x0238, 6).SequenceEqual(expected.AsSpan(0x0238, 6)) &&
                    actual.AsSpan(0x074E, 2).SequenceEqual(expected.AsSpan(0x074E, 2)) &&
                    actual.AsSpan(0x4E06, 2).SequenceEqual(expected.AsSpan(0x4E06, 2)) &&
                    actual.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)),
                "C2 Magic Arrow cancellation differs from native.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        Console.WriteLine("PASS C2 Magic Arrow cast and target: native pending, cancellation, floor outcomes, adjacent Huge Ogre hit/retaliation, exact time/RNG/records; other creature targets refuse atomically.");
    }

    static void CheckCreateTrapsSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-create-traps-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == CreateTrapsSpellResultHash &&
                root.GetProperty("traces").GetArrayLength() == 5,
            "C2 Create Traps spell-cast fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            Require(setup.GetProperty("spellIndex").GetInt32() == 32 && setup.GetProperty("manaCost").GetInt32() == 9 &&
                    setup.GetProperty("castingTime").GetInt32() == 50 && trace.GetProperty("nativeReturn").GetInt32() == 1,
                "C2 native Create Traps setup or result changed.");
            foreach (string key in new[] { "learningSlice", "castSlice", "dispatcherSlice", "trapHandlerSlice", "trapTypeSlice", "trapCreateSlice", "neighborSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Create Traps {key} instruction slice changed.");
            }
            int level = setup.GetProperty("levelIndex").GetInt32();
            int expectedTraps = level == 3 ? (setup.GetProperty("player")[0].GetInt32() == 12 ? 4 : 1) : 0;
            Require(trace.GetProperty("traps").GetArrayLength() == expectedTraps &&
                    trace.GetProperty("messages").GetArrayLength() == 1,
                "C2 native Create Traps trap count or message changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 32);
            if (level != 3)
            {
                Require(!spell.CanCast, "C2 Create Traps remained castable on the captured type-three level.");
                byte[] guardedData = world.Player.Data.ToArray();
                var guardedRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                bool refused = false;
                try { _ = session.CastSpell(32); }
                catch (NotSupportedException ex) when (ex.Message.Contains("type-two level descriptor", StringComparison.Ordinal)) { refused = true; }
                var unchanged = new ItemStore(session.World, image).Records;
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(guardedData) &&
                        unchanged.Count == guardedRecords.Count && guardedRecords.All(pair =>
                            unchanged.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                    "C2 Create Traps type-three level did not refuse before mutation.");
                continue;
            }
            Require(spell.Name == "Create Traps" && spell.ManaCost == 9 && spell.CanCast,
                "C2 learned Create Traps is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(32);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(result.Messages.SequenceEqual(new[] { "You feel endangered!!" }) &&
                    world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
                "C2 managed Create Traps map, allocation table, mana, time or RNG differs from native.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

            RecoveredEpisodeTwoStartWorld noFloor = RestoreWorld(trace.GetProperty("initial"));
            noFloor.Player.Data[0x4E23] = 12; noFloor.Player.Data[0x4E22] = 1;
            byte[] noFloorData = noFloor.Player.Data.ToArray();
            var noFloorRecords = new ItemStore(noFloor, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var noFloorSession = new EpisodeTwoStartSession(image, noFloor, importedPartOne: false, showPartOneStory: false);
            bool noFloorRefused = false;
            try { _ = noFloorSession.CastSpell(32); }
            catch (NotSupportedException ex) when (ex.Message.Contains("at least one adjacent recovered floor cell", StringComparison.Ordinal)) { noFloorRefused = true; }
            var noFloorAfter = new ItemStore(noFloorSession.World, image).Records;
            Require(noFloorRefused && noFloorSession.World.Player.Data.AsSpan().SequenceEqual(noFloorData) &&
                    noFloorAfter.Count == noFloorRecords.Count && noFloorRecords.All(pair =>
                        noFloorAfter.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                "C2 Create Traps with no adjacent floor did not refuse before mutation.");
        }
    }

    static void CheckSpellOverdrawFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-spell-overdraw-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == SpellOverdrawResultHash && root.GetProperty("traces").GetArrayLength() == 4,
            "C2 spell-overdraw fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "castSlice", "effectSlice", "timeSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 overdraw {key} instruction slice changed.");
            }
            bool accepted = setup.GetProperty("dialogResponse").GetInt32() != 7;
            Require(trace.GetProperty("dialogCalls").GetArrayLength() == 1 &&
                    trace.GetProperty("dialogCalls")[0].GetProperty("response").GetInt32() == setup.GetProperty("dialogResponse").GetInt32() &&
                    trace.GetProperty("dialogCalls")[0].GetProperty("text").GetString() == "Cast Spell" &&
                    trace.GetProperty("dialogCalls")[0].GetProperty("caption").GetString() == "You don't have enough mana.  Casting this spell may damage your health. Continue?" &&
                    trace.GetProperty("nativeReturn").GetInt32() == (accepted ? (trace.GetProperty("name").GetString() == "accepted-fatal-constitution-loss" ? 0 : 1) : 7),
                $"C2 overdraw native confirmation outcome changed at {trace.GetProperty("name").GetString()}.");
            string[] expectedMessages = trace.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            int? initialHealth = setup.GetProperty("initialHealth").ValueKind == JsonValueKind.Null ? null : setup.GetProperty("initialHealth").GetInt32();
            int? initialMaximumHealth = setup.GetProperty("initialMaximumHealth").ValueKind == JsonValueKind.Null ? null : setup.GetProperty("initialMaximumHealth").GetInt32();
            int? initialConstitution = setup.GetProperty("initialConstitution").ValueKind == JsonValueKind.Null ? null : setup.GetProperty("initialConstitution").GetInt32();
            if (initialHealth is int health) ItemStore.Put(world.Player.Data, 0x4E02, (ushort)health);
            if (initialMaximumHealth is int maximumHealth) ItemStore.Put(world.Player.Data, 0x4E04, (ushort)maximumHealth);
            if (initialConstitution is int constitution)
            {
                world.Player.Data[0x4DEE + 2] = world.Player.Data[0x4DF2 + 2] = (byte)constitution;
            }
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 0);
            Require(spell.CanCast && spell.ManaCost == 1 && spell.Name == "Heal Minor Wounds",
                "C2 overdraw spell is not offered for confirmation when mana is insufficient.");
            EpisodeTwoSpellCastResult result = session.CastSpell(0, continueOverdraw: accepted);
            byte[] actual = session.World.Player.Data;
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(result.Messages.SequenceEqual(expectedMessages) &&
                    actual.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)) &&
                    actual.AsSpan(0x4D5C, 3).SequenceEqual(expected.AsSpan(0x4D5C, 3)) &&
                    actual.AsSpan(0x4DEE, 0x14).SequenceEqual(expected.AsSpan(0x4DEE, 0x14)) &&
                    actual.AsSpan(0x4E02, 8).SequenceEqual(expected.AsSpan(0x4E02, 8)) &&
                    actual.AsSpan(0x4FCA, 4).SequenceEqual(expected.AsSpan(0x4FCA, 4)) &&
                    actual[0x4FCE] == expected[0x4FCE] && actual.AsSpan(0x4E94, 80).SequenceEqual(expected.AsSpan(0x4E94, 80)) &&
                    actual.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)),
                $"C2 managed spell overdraw differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }

        JsonElement acceptedTrace = root.GetProperty("traces")[1];
        RecoveredEpisodeTwoStartWorld missingConfirmationWorld = RestoreWorld(acceptedTrace.GetProperty("before"));
        byte[] before = missingConfirmationWorld.Player.Data.ToArray();
        var missingConfirmation = new EpisodeTwoStartSession(image, missingConfirmationWorld, importedPartOne: false, showPartOneStory: false);
        bool refused = false;
        try { _ = missingConfirmation.CastSpell(0); }
        catch (NotSupportedException ex) when (ex.Message == "C2 spell overdraw requires confirmation.") { refused = true; }
        Require(refused && missingConfirmation.World.Player.Data.AsSpan().SequenceEqual(before),
            "C2 overdraw without a user answer did not refuse atomically.");
    }

    static void CheckLevitationSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-levitation-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == LevitationSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Levitation spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice", "timedEffectSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Levitation {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You float into the air!",
            "C2 native Levitation cast result changed.");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 11);
        Require(spell.Name == "Levitation" && spell.ManaCost == 3 && spell.CanCast,
            "C2 learned Levitation is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(11);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        byte[] data = world.Player.Data;
        Require(result.Messages.SequenceEqual(new[] { "You float into the air!" }) &&
                data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                data.AsSpan(0x4E06, 2).SequenceEqual(expectedData.AsSpan(0x4E06, 2)) &&
                data.AsSpan(0x4A34, 2).SequenceEqual(expectedData.AsSpan(0x4A34, 2)) &&
                data.AsSpan(0x4F1E, 10).SequenceEqual(expectedData.AsSpan(0x4F1E, 10)) &&
                data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed Levitation mana, timed effect, clock, calendar, RNG or message differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        foreach ((int offset, byte[] mutation, string refusal) in new[]
        {
            (0x4E06, new byte[] { 2, 0 }, "insufficient mana"),
            (0x4A34, new byte[] { 1, 0 }, "overlapping timed effect")
        })
        {
            world = RestoreWorld(trace.GetProperty("before"));
            mutation.CopyTo(world.Player.Data, offset);
            byte[] beforeData = world.Player.Data.ToArray();
            var beforeRecords = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var refused = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            bool threw = false;
            try { _ = refused.CastSpell(11); }
            catch (NotSupportedException) { threw = true; }
            Require(threw && refused.World.Player.Data.AsSpan().SequenceEqual(beforeData) &&
                    beforeRecords.Count == refused.World.Player.Items.Count && beforeRecords.All(pair =>
                        refused.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                $"C2 Levitation {refusal} did not refuse before mutation.");
        }
    }

    static void CheckHealMajorSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-heal-major-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == HealMajorSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 5,
            "C2 Heal Major Wounds spell-cast fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Heal Major Wounds {key} instruction slice changed.");
            }
            Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    trace.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                "C2 native Heal Major Wounds cast result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 27);
            Require(spell.Name == "Heal Major Wounds" && spell.ManaCost == 7 && spell.CanCast,
                "C2 learned Heal Major Wounds is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(27);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(result.Messages.SequenceEqual(new[] { "You feel healthier!" }) &&
                    world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
                $"C2 managed Heal Major Wounds cast differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        RequireHealingRefusal(image, root.GetProperty("traces")[0], 27);
    }

    static void CheckIdentifySpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-identify-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == IdentifySpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Identify spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "identifyEffectSlice", "itemSelectorSlice", "selectorMappingSlice", "itemKnowledgeSlice", "itemNameSlice", "menuRefreshSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Identify {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 0 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "Enchanted Amulet of Kings",
            "C2 native Identify result changed.");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        ushort handle = setup.GetProperty("selectedHandle").GetUInt16();
        EpisodeTwoSessionSnapshot state = session.Snapshot();
        EpisodeTwoSpellView spell = state.Spells.Single(item => item.Index == 10);
        ItemView[] targets = state.IdentifyTargets ?? throw new InvalidDataException("C2 Identify targets were not exposed.");
        Require(spell.Name == "Identify" && spell.ManaCost == 3 && spell.CanCast &&
                targets.Select(item => item.Handle).SequenceEqual(new[] { handle }),
            "C2 Identify target selection or castability differs from the captured selector.");
        EpisodeTwoSpellCastResult result = session.CastSpell(10, handle);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(new[] { "Enchanted Amulet of Kings" }) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Identify record flags, discovery bits, mana or casting time differ from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        var refused = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        byte[] beforeData = refused.World.Player.Data.ToArray();
        bool refusedMissingTarget = false;
        try { _ = refused.CastSpell(10); }
        catch (ArgumentException) { refusedMissingTarget = true; }
        Require(refusedMissingTarget && refused.World.Player.Data.AsSpan().SequenceEqual(beforeData),
            "C2 Identify without a selected item did not refuse before mutation.");
        bool refusedUncarriedTarget = false;
        try { _ = refused.CastSpell(10, 0x1234); }
        catch (ArgumentException) { refusedUncarriedTarget = true; }
        Require(refusedUncarriedTarget && refused.World.Player.Data.AsSpan().SequenceEqual(beforeData),
            "C2 Identify with an uncarried handle did not refuse before mutation.");
    }

    static void CheckHealingSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-healing-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == HealingSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 5,
            "C2 Healing spell-cast fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Healing {key} instruction slice changed.");
            }
            Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    trace.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                "C2 native Healing cast result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 30);
            Require(spell.Name == "Healing" && spell.ManaCost == 9 && spell.CanCast,
                "C2 learned Healing is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(30);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(result.Messages.SequenceEqual(new[] { "You feel healthier!" }) &&
                    world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
                $"C2 managed Healing cast differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }

        RecoveredEpisodeTwoStartWorld alteredWorld = RestoreWorld(root.GetProperty("traces")[0].GetProperty("before"));
        alteredWorld.Player.Data[0x55C + 30 * 12] = 8;
        byte[] beforeData = alteredWorld.Player.Data.ToArray();
        var refused = new EpisodeTwoStartSession(image, alteredWorld, importedPartOne: false, showPartOneStory: false);
        bool refusedChangedCost = false;
        try { _ = refused.CastSpell(30); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Healing mana cost", StringComparison.Ordinal)) { refusedChangedCost = true; }
        Require(refusedChangedCost && refused.World.Player.Data.AsSpan().SequenceEqual(beforeData),
            "C2 Healing with an unrecovered mana cost did not refuse before mutation.");
    }

    static void CheckRemoveCurseSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-remove-curse-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == RemoveCurseSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Remove Curse spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "removeCurseEffectSlice", "itemSelectorSlice", "selectorMappingSlice", "menuRefreshSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Remove Curse {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 0 && trace.GetProperty("statusCalls").GetArrayLength() == 0,
            "C2 native Remove Curse result changed.");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        ushort handle = setup.GetProperty("selectedHandle").GetUInt16();
        EpisodeTwoSessionSnapshot state = session.Snapshot();
        EpisodeTwoSpellView spell = state.Spells.Single(item => item.Index == 17);
        Require(setup.GetProperty("selectorMode").GetInt32() == 0x19 && setup.GetProperty("nativeSelectorOrdinal").GetInt32() == 0 &&
                spell.Name == "Remove Curse" && spell.ManaCost == 4 && spell.CanCast &&
                state.RemoveCurseTargets!.Select(item => item.Handle).SequenceEqual(new[] { handle }),
            "C2 Remove Curse selector or castability differs from the captured native target.");
        EpisodeTwoSpellCastResult result = session.CastSpell(17, handle);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.Length == 0 &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Remove Curse flags, mana or casting time differ from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        ushort uncursedHandle = setup.GetProperty("selectedHandle").GetUInt16();
        new ItemStore(world, image).Record(uncursedHandle)[9] = 0x03;
        byte[] beforeData = world.Player.Data.ToArray();
        var refused = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        bool refusedUncursed = false;
        try { _ = refused.CastSpell(17, uncursedHandle); }
        catch (ArgumentException) { refusedUncursed = true; }
        Require(refusedUncursed && refused.World.Player.Data.AsSpan().SequenceEqual(beforeData) &&
                new ItemStore(refused.World, image).Record(uncursedHandle)[9] == 0x03,
            "C2 Remove Curse with an uncursed item did not refuse before mutation.");
    }

    static void CheckHealMediumSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-heal-medium-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == HealMediumSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 5,
            "C2 Heal Medium Wounds spell-cast fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Heal Medium Wounds {key} instruction slice changed.");
            }
            Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    trace.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                "C2 native Heal Medium Wounds cast result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 14);
            Require(spell.Name == "Heal Medium Wounds" && spell.ManaCost == 4 && spell.CanCast,
                "C2 learned Heal Medium Wounds is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(14);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            byte[] data = world.Player.Data;
            Require(result.Messages.SequenceEqual(new[] { "You feel healthier!" }) &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    data.AsSpan(0x4E02, 8).SequenceEqual(expectedData.AsSpan(0x4E02, 8)) &&
                    data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed Heal Medium Wounds cast differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        RequireHealingRefusal(image, root.GetProperty("traces")[0], 14);
    }

    static void CheckPhaseDoorSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-phase-door-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == PhaseDoorSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 384,
            "C2 Phase Door spell-cast fixture identity changed.");

        RecoveredEpisodeTwoStartWorld viewportWorld = RestoreWorld(root.GetProperty("traces")[0].GetProperty("before"));
        ItemStore.Put(viewportWorld.Player.Data, 0x4A64, 1);
        byte[] guardedData = viewportWorld.Player.Data.ToArray();
        var guarded = new EpisodeTwoStartSession(image, viewportWorld, importedPartOne: false, showPartOneStory: false);
        var guardedRecords = new ItemStore(guarded.World, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool viewportRefused = false;
        try { _ = guarded.CastSpell(4); }
        catch (NotSupportedException ex) when (ex.Message.Contains("outside recovered map bounds", StringComparison.Ordinal)) { viewportRefused = true; }
        var afterGuardRecords = new ItemStore(guarded.World, image).Records;
        Require(viewportRefused && guarded.World.Player.Data.AsSpan().SequenceEqual(guardedData) &&
                afterGuardRecords.Count == guardedRecords.Count && guardedRecords.All(pair =>
                    afterGuardRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Phase Door non-full-map room viewport did not refuse atomically.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice", "destinationSlice", "animationSlice", "positionRoutineSlice", "roomViewportSlice", "tileEventSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Phase Door {key} instruction slice changed.");
            }
            int viewportWidth = setup.GetProperty("viewportWidth").GetInt32();
            int viewportHeight = setup.GetProperty("viewportHeight").GetInt32();
            int viewportLeft = setup.GetProperty("viewportLeft").GetInt32();
            int viewportTop = setup.GetProperty("viewportTop").GetInt32();
            Require(trace.GetProperty("nativeReturn").GetInt32() is 0 or 1 && trace.GetProperty("statusCalls").GetArrayLength() == 0 &&
                    (viewportWidth, viewportHeight, viewportLeft, viewportTop) is
                        (25, 25, 0, 0) or (12, 10, 5, 15) or (10, 8, 8, 17),
                "C2 native Phase Door spell-cast result or viewport setup changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            byte[] fixtureBeforeData = world.Player.Data;
            Require(BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x4A64)) == viewportWidth &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x4E6E)) == viewportHeight &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x3D92)) == viewportLeft &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x4CEE)) == viewportTop &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x4EE4)) == viewportLeft + viewportWidth &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x3D06)) == viewportTop + viewportHeight &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x0244)) == 3 &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x0242)) == 3,
                "C2 native Phase Door fixture viewport dimensions and bounds disagree.");
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 4);
            Require(spell.Name == "Phase Door" && spell.ManaCost == 1 && spell.CanCast,
                "C2 learned Phase Door is not exposed as castable.");
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            EpisodeTwoSpellCastResult result = session.CastSpell(4);
            world = session.World;
            byte[] data = world.Player.Data;
            Require(result.Messages.Length == 0 &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    data.AsSpan(0x4E06, 2).SequenceEqual(expectedData.AsSpan(0x4E06, 2)) &&
                    data.AsSpan(0x4E22, 6).SequenceEqual(expectedData.AsSpan(0x4E22, 6)) &&
                    data.AsSpan(0x3D92, 2).SequenceEqual(expectedData.AsSpan(0x3D92, 2)) &&
                    data.AsSpan(0x4EE4, 2).SequenceEqual(expectedData.AsSpan(0x4EE4, 2)) &&
                    data.AsSpan(0x4CEE, 2).SequenceEqual(expectedData.AsSpan(0x4CEE, 2)) &&
                    data.AsSpan(0x3D06, 2).SequenceEqual(expectedData.AsSpan(0x3D06, 2)) &&
                    data.AsSpan(0x4A64, 2).SequenceEqual(expectedData.AsSpan(0x4A64, 2)) &&
                    data.AsSpan(0x4E6E, 2).SequenceEqual(expectedData.AsSpan(0x4E6E, 2)) &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed Phase Door seed{setup.GetProperty("randomSeed").GetUInt32()} position, viewport, map, mana, time, calendar or RNG differs from native: position={data.AsSpan(0x4E22, 6).SequenceEqual(expectedData.AsSpan(0x4E22, 6))}, viewport={data.AsSpan(0x3D92, 2).SequenceEqual(expectedData.AsSpan(0x3D92, 2))}/{data.AsSpan(0x4EE4, 2).SequenceEqual(expectedData.AsSpan(0x4EE4, 2))}/{data.AsSpan(0x4CEE, 2).SequenceEqual(expectedData.AsSpan(0x4CEE, 2))}/{data.AsSpan(0x3D06, 2).SequenceEqual(expectedData.AsSpan(0x3D06, 2))}, actual={Convert.ToHexString(data.AsSpan(0x3D92, 2))}/{Convert.ToHexString(data.AsSpan(0x4EE4, 2))}/{Convert.ToHexString(data.AsSpan(0x4CEE, 2))}/{Convert.ToHexString(data.AsSpan(0x3D06, 2))}, expected={Convert.ToHexString(expectedData.AsSpan(0x3D92, 2))}/{Convert.ToHexString(expectedData.AsSpan(0x4EE4, 2))}/{Convert.ToHexString(expectedData.AsSpan(0x4CEE, 2))}/{Convert.ToHexString(expectedData.AsSpan(0x3D06, 2))}, map={data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000))}, rng={data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4))}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
    }

    static void CheckTeleportSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-teleport-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == TeleportSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 48 &&
                root.GetProperty("roomEventResultSha256").GetString() == TeleportRoomEventResultHash &&
                root.GetProperty("roomEventTraces").GetArrayLength() == 24,
            "C2 Teleport spell-cast fixture identity changed.");

        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            Require(setup.GetProperty("spellIndex").GetInt32() == 25 && setup.GetProperty("playerLevel").GetInt32() == 1 &&
                    setup.GetProperty("manaCost").GetInt32() == 4 && setup.GetProperty("castingTime").GetInt32() == 50 &&
                    setup.GetProperty("actorFlags").GetInt32() == 0x0202 && trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    trace.GetProperty("statusCalls").GetArrayLength() == 0,
                "C2 native Teleport spell setup or result changed.");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "teleportSlice", "destinationSearchSlice", "openTileSearchSlice", "distanceSlice", "randomSlice", "relocationSlice", "playerPositionSlice", "viewportSlice", "visibilitySlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Teleport {key} instruction slice changed.");
            }
            int viewportWidth = setup.GetProperty("viewportWidth").GetInt32();
            int viewportHeight = setup.GetProperty("viewportHeight").GetInt32();
            int viewportLeft = setup.GetProperty("viewportLeft").GetInt32();
            int viewportTop = setup.GetProperty("viewportTop").GetInt32();
            Require((viewportWidth, viewportHeight, viewportLeft, viewportTop) is
                        (25, 25, 0, 0) or (12, 10, 5, 15) or (10, 8, 8, 17),
                "C2 native Teleport viewport setup changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            byte[] beforeData = world.Player.Data;
            Require(beforeData[0x4E0A] == 1 &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x4A64)) == viewportWidth &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x4E6E)) == viewportHeight &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x3D92)) == viewportLeft &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x4CEE)) == viewportTop &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x4EE4)) == viewportLeft + viewportWidth &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x3D06)) == viewportTop + viewportHeight,
                "C2 native Teleport before-state viewport or level disagrees with setup.");
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 25);
            Require(spell.Name == "Teleport" && spell.ManaCost == 4 && spell.CanCast,
                "C2 learned Teleport is not exposed as castable.");
            EpisodeTwoSpellCastResult result;
            try { result = session.CastSpell(25); }
            catch (NotSupportedException ex)
            {
                throw new InvalidDataException($"C2 Teleport rejected native trace {trace.GetProperty("name").GetString()}.", ex);
            }
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            byte[] data = world.Player.Data;
            int destinationCell = 0x0CF2 + (expectedData[0x4E22] * 64 + expectedData[0x4E23]) * 3;
            bool timeMatches = data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4));
            bool positionMatches = data.AsSpan(0x4E22, 6).SequenceEqual(expectedData.AsSpan(0x4E22, 6));
            bool viewportMatches = data.AsSpan(0x3D92, 2).SequenceEqual(expectedData.AsSpan(0x3D92, 2)) &&
                data.AsSpan(0x4EE4, 2).SequenceEqual(expectedData.AsSpan(0x4EE4, 2)) &&
                data.AsSpan(0x4CEE, 2).SequenceEqual(expectedData.AsSpan(0x4CEE, 2)) &&
                data.AsSpan(0x3D06, 2).SequenceEqual(expectedData.AsSpan(0x3D06, 2)) &&
                data.AsSpan(0x4A64, 2).SequenceEqual(expectedData.AsSpan(0x4A64, 2)) &&
                data.AsSpan(0x4E6E, 2).SequenceEqual(expectedData.AsSpan(0x4E6E, 2));
            bool mapMatches = data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000));
            bool manaMatches = data.AsSpan(0x4E06, 2).SequenceEqual(expectedData.AsSpan(0x4E06, 2));
            bool rngMatches = data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4));
            bool scheduledStateMatches = data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3));
            Require((expectedData[destinationCell + 1] & 0x08) == 0 && result.Messages.Length == 0 && timeMatches &&
                    scheduledStateMatches && manaMatches &&
                    positionMatches && viewportMatches && mapMatches && rngMatches,
                $"C2 managed Teleport seed{setup.GetProperty("randomSeed").GetUInt32()} differs: time={timeMatches}, position={positionMatches}, viewport={viewportMatches}, map={mapMatches}, mana={manaMatches}, RNG={rngMatches}, scheduler={scheduledStateMatches}, messages={result.Messages.Length}, actual destination=({data[0x4E23]},{data[0x4E22]}), native=({expectedData[0x4E23]},{expectedData[0x4E22]}), RNG actual/native={Convert.ToHexString(data.AsSpan(0x4FCA, 4))}/{Convert.ToHexString(expectedData.AsSpan(0x4FCA, 4))}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        }

        foreach (JsonElement trace in root.GetProperty("roomEventTraces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            JsonElement slice = setup.GetProperty("roomRevealSlice");
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                "C2 native room-reveal instruction slice changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult result = session.CastSpell(25);
            world = session.World;
            byte[] data = world.Player.Data;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            int x = expectedData[0x4E23], y = expectedData[0x4E22], cell = 0x0CF2 + (y * 64 + x) * 3;
            Require(result.Messages.Length == 0 && (data[cell + 1] & 0x08) == 0 &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    data.AsSpan(0x4E06, 2).SequenceEqual(expectedData.AsSpan(0x4E06, 2)) &&
                    data.AsSpan(0x4E22, 6).SequenceEqual(expectedData.AsSpan(0x4E22, 6)) &&
                    data.AsSpan(0x3D92, 2).SequenceEqual(expectedData.AsSpan(0x3D92, 2)) &&
                    data.AsSpan(0x4EE4, 2).SequenceEqual(expectedData.AsSpan(0x4EE4, 2)) &&
                    data.AsSpan(0x4CEE, 2).SequenceEqual(expectedData.AsSpan(0x4CEE, 2)) &&
                    data.AsSpan(0x3D06, 2).SequenceEqual(expectedData.AsSpan(0x3D06, 2)) &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 Teleport room-event trace {trace.GetProperty("name").GetString()} differs from native map or player state.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
    }

    static void RunStatChangePotionTrace(NeImage image, JsonElement trace, string[] messages, int attribute, bool increase)
    {
        JsonElement setup = trace.GetProperty("setup");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        ushort handle = setup.GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(session.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
            $"C2 stat-change potion subtype {setup.GetProperty("factorySubtype")} is not exposed for use.");
        EpisodeTwoItemUseResult result = session.Use(handle);
        world = session.World;
        byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(messages) && result.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)) &&
                world.Player.Data.AsSpan(0x3D7C, 4).SequenceEqual(expected.AsSpan(0x3D7C, 4)) &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expected.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4DEE, 20).SequenceEqual(expected.AsSpan(0x4DEE, 20)) &&
                world.Player.Data.AsSpan(0x4E02, 8).SequenceEqual(expected.AsSpan(0x4E02, 8)) &&
                world.Player.Data.AsSpan(0x4E14, 2).SequenceEqual(expected.AsSpan(0x4E14, 2)) &&
                world.Player.Data.AsSpan(0x4E16, 2).SequenceEqual(expected.AsSpan(0x4E16, 2)) &&
                world.Player.Data.AsSpan(0x4E18, 2).SequenceEqual(expected.AsSpan(0x4E18, 2)) &&
                (attribute != 0 || world.Player.Data.AsSpan(0x4E1E, 2).SequenceEqual(expected.AsSpan(0x4E1E, 2))),
            $"C2 stat-change potion subtype {setup.GetProperty("factorySubtype")} differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        if (setup.GetProperty("base").GetInt32() == 45)
        {
            RecoveredEpisodeTwoStartWorld unsupportedWorld = RestoreWorld(trace.GetProperty("before"));
            unsupportedWorld.Player.Data[0x4DF6 + attribute] = 1;
            byte[] unsupportedData = unsupportedWorld.Player.Data.ToArray();
            var unsupportedRecords = new ItemStore(unsupportedWorld, image).Records
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            bool refused = false;
            try { _ = new EpisodeTwoStartSession(image, unsupportedWorld, importedPartOne: false, showPartOneStory: false).Use(handle); }
            catch (NotSupportedException ex) when (ex.Message.Contains("no active modifiers", StringComparison.Ordinal)) { refused = true; }
            var unchanged = new ItemStore(unsupportedWorld, image).Records;
            Require(refused && unsupportedWorld.Player.Data.AsSpan().SequenceEqual(unsupportedData) &&
                    unchanged.Count == unsupportedRecords.Count && unsupportedRecords.All(pair =>
                        unchanged.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                "C2 stat-change potion did not refuse an unrecovered modifier state before mutation.");
        }
    }

    static void RequireHealingRefusal(NeImage image, JsonElement trace, int index)
    {
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        BinaryPrimitives.WriteInt16LittleEndian(world.Player.Data.AsSpan(0x4E02), -1);
        byte[] beforeData = world.Player.Data.ToArray();
        var beforeRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(!session.Snapshot().Spells.Single(spell => spell.Index == index).CanCast,
            $"C2 healing spell {index} remained castable with invalid health.");
        bool refused = false;
        try { _ = session.CastSpell(index); }
        catch (NotSupportedException) { refused = true; }
        var afterRecords = new ItemStore(session.World, image).Records;
        Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(beforeData) &&
                afterRecords.Count == beforeRecords.Count && beforeRecords.All(pair =>
                    afterRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            $"C2 healing spell {index} with invalid health did not refuse before mutation.");
    }

    static RecoveredEpisodeTwoStartWorld RestoreWorld(JsonElement input)
    {
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        var records = input.GetProperty("allocations").EnumerateArray().ToDictionary(
            allocation => allocation.GetProperty("handle").GetUInt16(),
            allocation => Convert.FromHexString(allocation.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort objectHandle = ItemStore.Word(data, 0x4A66 + index * 2);
            if (objectHandle == 0) continue;
            handles.Add((byte)index, objectHandle); objects.Add((byte)index, records[objectHandle]); records.Remove(objectHandle);
        }
        ushort playerHandle = ItemStore.Word(data, 0x4EF0);
        return new(new(data, playerHandle, records), checked((short)ItemStore.Word(data, 0x038A)),
            checked((short)ItemStore.Word(data, 0x0388)), new(data[0x4E23], data[0x4E22]), objects, handles);
    }

    static void CompareRecords(IReadOnlyDictionary<ushort, byte[]> actual, JsonElement expected)
    {
        Require(actual.Count == expected.GetArrayLength(), $"C2 item-use heap ownership count differs from native: managed={actual.Count}, native={expected.GetArrayLength()}.");
        foreach (JsonElement item in expected.EnumerateArray())
        {
            ushort handle = item.GetProperty("handle").GetUInt16(); byte[] wanted = Convert.FromHexString(item.GetProperty("hex").GetString()!);
            Require(actual.TryGetValue(handle, out byte[]? raw) && raw.AsSpan().SequenceEqual(wanted),
                $"C2 item-use record {handle:x4} differs from native.");
        }
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
