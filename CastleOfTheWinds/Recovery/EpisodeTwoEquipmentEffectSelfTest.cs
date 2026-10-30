using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoEquipmentEffectSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-equipment-effects-oracle.json.gz"));
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) ==
                "9ca955458857ed5b85f4be9cc5746f08bc7200c160b04a235b9c003d20b06f58",
            "C2 equipment-effect fixture bytes changed.");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(games[1].Sha256 == root.GetProperty("sourceSha256").GetString(), "C2 equipment-effect source changed.");
        foreach (JsonElement slice in root.GetProperty("instructionSlices").EnumerateArray())
        {
            int segmentIndex = slice.GetProperty("segmentIndex").GetInt32();
            byte[] code = games[1].Data(games[1].Segments[segmentIndex]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                "C2 equipment-effect instruction slice changed.");
        }
        string callbackPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-equipment-callbacks-oracle.json.gz"));
        using var callbackFile = File.OpenRead(callbackPath);
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(callbackPath))) ==
                "e1782116d1dde7b66f50af9ad7416d208c2c71e7197f40f4d97fcf8aa62bb89f",
            "C2 equipment callback fixture bytes changed.");
        using var callbackGzip = new GZipStream(callbackFile, CompressionMode.Decompress);
        using JsonDocument callbackFixture = JsonDocument.Parse(callbackGzip);
        JsonElement callbacks = callbackFixture.RootElement;
        Require(games[1].Sha256 == callbacks.GetProperty("sourceSha256").GetString(), "C2 equipment callback source changed.");
        string runePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-rune-of-return-spell-oracle.json.gz"));
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(runePath))) ==
                callbacks.GetProperty("runeFixtureCompressedSha256").GetString(),
            "C2 queued Rune expiry input fixture changed.");
        var data = new byte[0x10000];
        foreach (JsonElement attributeCase in callbacks.GetProperty("attributeModifier8Callbacks").EnumerateArray())
        {
            byte[] item = Convert.FromHexString(attributeCase.GetProperty("itemHex").GetString()!);
            Convert.FromHexString(attributeCase.GetProperty("before").GetString()!).CopyTo(data, 0);
            string[] equipped = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, item, true);
            MatchRange(data, attributeCase.GetProperty("equipped").GetProperty("data").GetString()!, 0x5000);
            Require(equipped.SequenceEqual(attributeCase.GetProperty("equipped").GetProperty("messages")
                    .EnumerateArray().Select(value => value.GetString())),
                "C2 attribute equip messages differ from native callbacks.");
            string[] removed = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, item, false);
            MatchRange(data, attributeCase.GetProperty("unequipped").GetProperty("data").GetString()!, 0x5000);
            Require(removed.SequenceEqual(attributeCase.GetProperty("unequipped").GetProperty("messages")
                    .EnumerateArray().Select(value => value.GetString())),
                "C2 attribute removal messages differ from native callbacks.");
        }
        Array.Clear(data);
        string actorFixturePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-generator-oracle.json.gz"));
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actorFixturePath))) ==
                callbacks.GetProperty("actorFixtureCompressedSha256").GetString(),
            "C2 equipment callback actor fixture input changed.");
        JsonElement actorExpiry = callbacks.GetProperty("equipmentDayExpiryWithActors");
        Require(actorExpiry.GetProperty("actorDispatches").GetInt32() == 8 &&
                actorExpiry.GetProperty("order").EnumerateArray().Select(value => value.GetString()).SequenceEqual(
                    Enumerable.Repeat<string?>("actor", 8).Append("expiry")),
            "C2 equipment actor fixture did not run all actors before the expiry callback.");
        string factoryPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-random-item-factories-oracle.json.gz"));
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(factoryPath))) ==
                callbacks.GetProperty("factoryFixtureCompressedSha256").GetString(),
            "C2 factory-ring equipment callback fixture input changed.");
        foreach (JsonElement slice in callbacks.GetProperty("instructionSlices").EnumerateArray())
        {
            int segmentIndex = slice.GetProperty("segmentIndex").GetInt32();
            byte[] code = games[1].Data(games[1].Segments[segmentIndex]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                "C2 equipment callback instruction slice changed.");
        }

        JsonElement cases = root.GetProperty("cases");
        foreach (JsonElement attributeCase in cases.GetProperty("attributeModifier8").EnumerateArray())
        {
            Convert.FromHexString(attributeCase.GetProperty("before").GetString()!).CopyTo(data, 0);
            string? message = EpisodeTwoEquipmentEffectRules.ApplyImmediate(data,
                attributeCase.GetProperty("kind").GetUInt16(),
                unchecked((ushort)attributeCase.GetProperty("parameter").GetInt32()), 8, 0, false);
            MatchRange(data, attributeCase.GetProperty("after").GetString()!, 0x5000);
            string[] messages = message is null ? [] : [message];
            Require(messages.SequenceEqual(attributeCase.GetProperty("messages").EnumerateArray()
                    .Select(value => value.GetString())),
                "C2 Modifier8 equipment message differs from the native effect dispatcher.");
        }
        foreach (JsonElement healthCase in cases.GetProperty("healthEffect10").EnumerateArray())
        {
            Convert.FromHexString(healthCase.GetProperty("before").GetString()!).CopyTo(data, 0);
            EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 10,
                healthCase.GetProperty("parameter").GetUInt16(), healthCase.GetProperty("flags").GetUInt16(), 0,
                healthCase.GetProperty("reverse").GetBoolean());
            MatchRange(data, healthCase.GetProperty("after").GetString()!, 0x5000);
        }
        foreach (JsonElement levelCase in cases.GetProperty("levelEffect11").EnumerateArray())
        {
            Convert.FromHexString(levelCase.GetProperty("before").GetString()!).CopyTo(data, 0);
            EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 11,
                levelCase.GetProperty("parameter").GetUInt16(), 0, 0,
                levelCase.GetProperty("reverse").GetBoolean());
            MatchRange(data, levelCase.GetProperty("after").GetString()!, 0x5000);
        }
        foreach (JsonElement manaCase in cases.GetProperty("manaEffect12").EnumerateArray())
        {
            Convert.FromHexString(manaCase.GetProperty("before").GetString()!).CopyTo(data, 0);
            string? message = EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 12,
                manaCase.GetProperty("parameter").GetUInt16(), 1, 0,
                manaCase.GetProperty("reverse").GetBoolean());
            MatchRange(data, manaCase.GetProperty("after").GetString()!, 0x5000);
            MatchMessages(message, manaCase.GetProperty("messages"));
        }
        JsonElement criticalCase = cases.GetProperty("attributeCritical");
        Convert.FromHexString(criticalCase.GetProperty("before").GetString()!).CopyTo(data, 0);
        List<string> criticalMessages = [];
        string? primaryMessage = EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 4,
            unchecked((ushort)-10), 8, 0, false, additionalMessages: criticalMessages);
        MatchRange(data, criticalCase.GetProperty("after").GetString()!, 0x5000);
        Require((primaryMessage is null ? [] : new[] { primaryMessage }).Concat(criticalMessages).SequenceEqual(
                criticalCase.GetProperty("messages").EnumerateArray().Select(value => value.GetString())),
            "C2 critical attribute messages or order differ from the native dispatcher.");
        byte[] criticalItem = Convert.FromHexString(callbacks.GetProperty("attributeModifier8Callbacks")[0]
            .GetProperty("itemHex").GetString()!);
        Convert.FromHexString(criticalCase.GetProperty("before").GetString()!).CopyTo(data, 0);
        string[] criticalItemMessages = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, criticalItem, true);
        MatchRange(data, criticalCase.GetProperty("after").GetString()!, 0x5000);
        Require(criticalItemMessages.SequenceEqual(criticalCase.GetProperty("messages").EnumerateArray()
                    .Select(value => value.GetString())),
            "C2 item callback did not preserve native critical attribute message order.");
        Array.Clear(data);

        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 1, 7, 0, 0, false);
        Match(data, cases.GetProperty("hitModifierOn"), (0x4E16, 2));
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 1, 7, 0, 0, true);
        Match(data, cases.GetProperty("hitModifierOff"), (0x4E16, 2));
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4E16), 0xFFFC);
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 1, 7, 0, 0, false);
        Match(data, cases.GetProperty("hitModifierWrapOn"), (0x4E16, 2));
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 1, 7, 0, 0, true);
        Match(data, cases.GetProperty("hitModifierWrapOff"), (0x4E16, 2));
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 2, 7, 0, 0, false);
        Match(data, cases.GetProperty("damageModifierOn"), (0x4E18, 2));
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 2, 7, 0, 0, true);
        Match(data, cases.GetProperty("damageModifierOff"), (0x4E18, 2));
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4E18), 0xFFFC);
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 2, 7, 0, 0, false);
        Match(data, cases.GetProperty("damageModifierWrapOn"), (0x4E18, 2));
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 2, 7, 0, 0, true);
        Match(data, cases.GetProperty("damageModifierWrapOff"), (0x4E18, 2));

        foreach (ushort kind in new ushort[] { 90, 97 })
        {
            Array.Clear(data);
            EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, kind, 1, 0, 0, false);
            string actual = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000)));
            Require(actual == cases.GetProperty($"noOp{kind}").GetProperty("afterSha256").GetString(),
                $"C2 effect kind {kind} changed gameplay data despite the native no-op branch.");
        }

        Array.Clear(data);
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 13, 3, 1, 4, false);
        Match(data, cases.GetProperty("attackOn"), (0x0090, 6));
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 13, 3, 1, 4, true);
        Match(data, cases.GetProperty("attackOff"), (0x0090, 6));

        Array.Clear(data);
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 14, 0x0048, 0x1234, 0xABCD, false);
        Match(data, cases.GetProperty("conditionalOn"), (0x4E2C, 2), (0x4E76, 24));
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 14, 0x0048, 0x1234, 0xABCD, true);
        Match(data, cases.GetProperty("conditionalOff"), (0x4E2C, 2), (0x4E76, 24));

        Array.Clear(data);
        byte[] weapon = Convert.FromHexString(callbacks.GetProperty("itemHex").GetString()!);
        EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 2, weapon, true);
        Match(data, cases.GetProperty("conditionalOn"), (0x4E2C, 2), (0x4E76, 24));
        MatchItemCallback(data, weapon, callbacks.GetProperty("callbacks").GetProperty("equipped"));
        EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 2, weapon, false);
        Match(data, cases.GetProperty("conditionalOff"), (0x4E2C, 2), (0x4E76, 24));
        MatchItemCallback(data, weapon, callbacks.GetProperty("callbacks").GetProperty("unequipped"));
        foreach (JsonProperty ringCase in callbacks.GetProperty("factoryRingCallbacks").EnumerateObject())
        {
            byte[] ring = Convert.FromHexString(ringCase.Value.GetProperty("itemHex").GetString()!);
            Array.Clear(data);
            string[] equipped = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 3, ring, true);
            MatchItemCallback(data, ring, ringCase.Value.GetProperty("equipped"), equipped);
            string[] unequipped = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 3, ring, false);
            MatchItemCallback(data, ring, ringCase.Value.GetProperty("unequipped"), unequipped);
        }
        MatchFactoryRingSessionEquip(games[1], callbacks.GetProperty("factoryRingCallbacks").GetProperty("8"));
        byte[] senseProbe = new byte[22]; senseProbe[0] = 9; senseProbe[8] = 1; senseProbe[10] = 1;
        ItemStore.Put(senseProbe, 12, 0x045D); ItemStore.Put(senseProbe, 16, 1);
        Require(EpisodeTwoEquipmentEffectRules.HasMonsterSenseActivation(3, senseProbe), "Immediate Detect Monsters animation was not selected.");
        ItemStore.Put(senseProbe, 16, 2);
        Require(!EpisodeTwoEquipmentEffectRules.HasMonsterSenseActivation(3, senseProbe), "A non-unit Detect Monsters effect selected the animation.");
        ItemStore.Put(senseProbe, 12, 0x845D); ItemStore.Put(senseProbe, 16, 1);
        Require(!EpisodeTwoEquipmentEffectRules.HasMonsterSenseActivation(3, senseProbe), "A scheduled Detect Monsters effect selected the animation.");
        MatchEquipmentDayExpiry(games[1], callbacks.GetProperty("equipmentDayExpiry"));
        foreach (JsonElement pendingExpiry in callbacks.GetProperty("pendingEquipmentDayExpiries").EnumerateArray())
            MatchEquipmentDayExpiry(games[1], pendingExpiry);
        MatchRuneQueuedExpiry(games[1], callbacks.GetProperty("runeQueuedExpiry"));
        MatchEquipmentDayExpiry(games[1], actorExpiry);
        MatchEquipmentDayExpiry(games[1], callbacks.GetProperty("pendingEquipmentDayExpiries")[0], unsupported: true);
        byte[] beforeSlotRefusal = data.ToArray();
        EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 7, weapon, true);
        Require(data.AsSpan().SequenceEqual(beforeSlotRefusal), "C2 free-hand effect callback changed state.");

        Array.Clear(data);
        JsonElement scheduledCase = callbacks.GetProperty("scheduledEffect");
        byte[] scheduledItem = Convert.FromHexString(scheduledCase.GetProperty("itemHex").GetString()!);
        byte[] beforeScheduled = data.ToArray();
        bool scheduledRefused = false;
        try { EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 3, scheduledItem, true); }
        catch (NotSupportedException) { scheduledRefused = true; }
        Require(scheduledRefused && data.AsSpan().SequenceEqual(beforeScheduled), "A scheduled equipment effect without its queue changed state.");
        TimedEffect scheduledCurrent = default;
        List<TimedEffect> scheduledPending = [];
        EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 3, scheduledItem, true,
            effect => ExpiringEffectRules.Insert(ref scheduledCurrent, scheduledPending, effect));
        Require(scheduledCurrent == ReadTimedEffect(scheduledCase.GetProperty("equippedCurrent")) && scheduledPending.Count == 0 &&
            scheduledCase.GetProperty("pendingHandle").GetUInt16() == 0,
            "C2 scheduled equipment activation differs from native 1050:1362/1068:0000.");
        scheduledCurrent = default;
        EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 3, scheduledItem, false,
            effect => ExpiringEffectRules.Insert(ref scheduledCurrent, scheduledPending, effect));
        Require(scheduledCurrent == ReadTimedEffect(scheduledCase.GetProperty("unequippedCurrent")) && scheduledPending.Count == 0,
            "C2 scheduled equipment removal differs from native 1050:1438/1068:0000.");

        JsonElement pendingCase = callbacks.GetProperty("pendingScheduledEffect");
        byte[] pendingBytes = Convert.FromHexString(pendingCase.GetProperty("allocation").GetString()!);
        Require(pendingCase.GetProperty("handle").GetUInt16() != 0 &&
                System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(pendingBytes) == 1 &&
                System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(pendingBytes.AsSpan(2)) == 1,
            "Native timed equipment effect did not allocate its pending expiry list.");
        TimedEffect pendingCurrent = new(400, 35, 0xFFFF, 0, 0);
        List<TimedEffect> pendingEffects = [];
        EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 3,
            Convert.FromHexString(pendingCase.GetProperty("itemHex").GetString()!), true,
            effect => ExpiringEffectRules.Insert(ref pendingCurrent, pendingEffects, effect));
        Require(pendingCurrent == ReadTimedEffect(pendingCase.GetProperty("current")) &&
                pendingEffects.Count == 1 && pendingEffects[0] == ReadTimedEffect(pendingBytes, 4),
            "C2 scheduled equipment effect differs from native current/pending expiry insertion.");
        MatchScheduledEquipmentSessionEquip(games[1], scheduledItem);

        Array.Clear(data);
        Convert.FromHexString("080001000b00480002001600800003002100a00004002c00").CopyTo(data, 0x4E76);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4E2C), 3);
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 14, 0x0048, 0, 0, true);
        Match(data, cases.GetProperty("conditionalCompaction"), (0x4E2C, 2), (0x4E76, 24));

        Array.Clear(data);
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 56, 5, 0, 0, false);
        Match(data, cases.GetProperty("traitOn"), (0x4E14, 2));
        EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 56, 5, 0, 0, true);
        Match(data, cases.GetProperty("traitOff"), (0x4E14, 2));
        foreach (JsonElement transition in cases.GetProperty("shieldTransitions").EnumerateArray())
        {
            System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E14),
                transition.GetProperty("current").GetInt16());
            string? message = EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 3,
                transition.GetProperty("parameter").GetUInt16(), 0, 0, transition.GetProperty("reverse").GetBoolean());
            Match(data, transition.GetProperty("state"), (0x4E14, 2));
            MatchMessages(message, transition.GetProperty("messages"));
        }
        foreach ((ushort kind, int index, string name) in new[]
                 { ((ushort)35, 0, "fire"), ((ushort)36, 1, "cold"), ((ushort)37, 2, "lightning"),
                   ((ushort)38, 3, "acid"), ((ushort)39, 4, "fear"), ((ushort)40, 5, "drainLife"),
                   ((ushort)41, 6, "confusion"), ((ushort)42, 7, "resistance42"), ((ushort)43, 8, "resistance43"),
                   ((ushort)44, 9, "resistance44"), ((ushort)45, 10, "resistance45"),
                   ((ushort)62, 11, "levitation"), ((ushort)93, 21, "monsterSense") })
        {
            Array.Clear(data);
            string? activated = EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, kind, 1, 0, 0, false);
            Match(data, cases.GetProperty(name + "On").GetProperty("state"), (0x4A1E + index * 2, 2));
            MatchMessages(activated, cases.GetProperty(name + "On").GetProperty("messages"));
            string? removed = EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, kind, 1, 0, 0, true);
            Match(data, cases.GetProperty(name + "Off").GetProperty("state"), (0x4A1E + index * 2, 2));
            MatchMessages(removed, cases.GetProperty(name + "Off").GetProperty("messages"));
            if (kind == 93) continue;
            foreach (JsonElement transition in cases.GetProperty(name + "Transitions").EnumerateArray())
            {
                System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4A1E + index * 2),
                    transition.GetProperty("current").GetInt16());
                string? message = EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, kind,
                    transition.GetProperty("parameter").GetUInt16(), 0, 0, transition.GetProperty("reverse").GetBoolean());
                Match(data, transition.GetProperty("state"), (0x4A1E + index * 2, 2));
                MatchMessages(message, transition.GetProperty("messages"));
            }
        }
        byte[] amuletEffect = new byte[22];
        amuletEffect[0] = 5; amuletEffect[8] = 1; amuletEffect[10] = 1;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(amuletEffect.AsSpan(12), 0x4428);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(amuletEffect.AsSpan(16), 1);
        Array.Clear(data);
        string[] amuletMessages = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, amuletEffect, true);
        Require(System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4A28)) == 1 &&
                amuletMessages.SequenceEqual(["You feel more resistant to Drain Life!"]),
            "C2 amulet immediate effect40 did not apply its native counter and message through the item callback.");
        JsonElement burden = callbacks.GetProperty("burdenEffect");
        byte[] burdenItem = Convert.FromHexString(burden.GetProperty("itemHex").GetString()!);
        byte[] burdenPlayer = Convert.FromHexString(burden.GetProperty("before").GetProperty("player").GetString()!);
        Array.Clear(data);
        string[] burdenApplied = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, burdenItem, true,
            playerRecord: burdenPlayer);
        Require(burdenApplied.SequenceEqual(burden.GetProperty("equipped").GetProperty("messages").EnumerateArray()
                    .Select(message => message.GetString())) &&
                burdenPlayer.AsSpan().SequenceEqual(Convert.FromHexString(burden.GetProperty("equipped").GetProperty("player").GetString()!)),
            "C2 Amulet of Burden equip did not match the native carried-weight record and message.");
        string[] burdenRemoved = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, burdenItem, false,
            playerRecord: burdenPlayer);
        Require(burdenRemoved.SequenceEqual(burden.GetProperty("unequipped").GetProperty("messages").EnumerateArray()
                    .Select(message => message.GetString())) &&
                burdenPlayer.AsSpan().SequenceEqual(Convert.FromHexString(burden.GetProperty("unequipped").GetProperty("player").GetString()!)),
            "C2 Amulet of Burden removal did not restore the native carried-weight record and message.");
        MatchBurdenSessionEquip(games[1], burdenItem);
        JsonElement healthEffect = callbacks.GetProperty("healthEffect10");
        byte[] healthItem = Convert.FromHexString(healthEffect.GetProperty("itemHex").GetString()!);
        Convert.FromHexString(healthEffect.GetProperty("before").GetString()!).CopyTo(data, 0);
        string[] healthEquipped = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, healthItem, true);
        MatchRange(data, healthEffect.GetProperty("equipped").GetProperty("data").GetString()!, 0x5000);
        Require(healthEquipped.SequenceEqual(healthEffect.GetProperty("equipped").GetProperty("messages")
                    .EnumerateArray().Select(message => message.GetString())),
            "C2 health-bonus equip did not match native state and message.");
        string[] healthRemoved = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, healthItem, false);
        MatchRange(data, healthEffect.GetProperty("unequipped").GetProperty("data").GetString()!, 0x5000);
        Require(healthRemoved.SequenceEqual(healthEffect.GetProperty("unequipped").GetProperty("messages")
                    .EnumerateArray().Select(message => message.GetString())),
            "C2 health-bonus removal did not match native state and message.");
        JsonElement levelEffect = callbacks.GetProperty("levelEffect11");
        byte[] levelItem = Convert.FromHexString(levelEffect.GetProperty("itemHex").GetString()!);
        Convert.FromHexString(levelEffect.GetProperty("before").GetString()!).CopyTo(data, 0);
        string[] levelEquipped = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, levelItem, true);
        MatchRange(data, levelEffect.GetProperty("equipped").GetProperty("data").GetString()!, 0x5000);
        Require(levelEquipped.SequenceEqual(levelEffect.GetProperty("equipped").GetProperty("messages")
                    .EnumerateArray().Select(message => message.GetString())),
            "C2 effect11 equip did not match native state and message.");
        string[] levelRemoved = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, levelItem, false);
        MatchRange(data, levelEffect.GetProperty("unequipped").GetProperty("data").GetString()!, 0x5000);
        Require(levelRemoved.SequenceEqual(levelEffect.GetProperty("unequipped").GetProperty("messages")
                    .EnumerateArray().Select(message => message.GetString())),
            "C2 effect11 removal did not match native state and message.");
        JsonElement manaEffect = callbacks.GetProperty("manaEffect12");
        byte[] manaItem = Convert.FromHexString(manaEffect.GetProperty("itemHex").GetString()!);
        Convert.FromHexString(manaEffect.GetProperty("before").GetString()!).CopyTo(data, 0);
        string[] manaEquipped = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, manaItem, true);
        MatchRange(data, manaEffect.GetProperty("equipped").GetProperty("data").GetString()!, 0x5000);
        Require(manaEquipped.SequenceEqual(manaEffect.GetProperty("equipped").GetProperty("messages")
                    .EnumerateArray().Select(message => message.GetString())),
            "C2 mana-bonus equip did not match native state and message.");
        string[] manaRemoved = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, 10, manaItem, false);
        MatchRange(data, manaEffect.GetProperty("unequipped").GetProperty("data").GetString()!, 0x5000);
        Require(manaRemoved.SequenceEqual(manaEffect.GetProperty("unequipped").GetProperty("messages")
                    .EnumerateArray().Select(message => message.GetString())),
            "C2 mana-bonus removal did not match native state and message.");
        Array.Clear(data);
        byte[] before = data.ToArray();
        bool rejected = false;
        try { EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 99, 0, 0, 0, false); }
        catch (NotSupportedException) { rejected = true; }
        Require(rejected && data.AsSpan().SequenceEqual(before), "Unknown C2 equipment effect changed state.");
        rejected = false;
        try { EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 4, 5, 0, 0, false); }
        catch (NotSupportedException) { rejected = true; }
        Require(rejected && data.AsSpan().SequenceEqual(before), "Unrecovered C2 attribute mask changed state.");
        rejected = false;
        try { EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 5, 5, 8, 0, false); }
        catch (NotSupportedException) { rejected = true; }
        Require(rejected && data.AsSpan().SequenceEqual(before), "Uncaptured C2 attribute delta changed state.");
        byte[] lowAttribute = new byte[0x10000];
        Convert.FromHexString(cases.GetProperty("attributeModifier8")[0].GetProperty("before").GetString()!).CopyTo(lowAttribute, 0);
        lowAttribute[0x4DFE] = unchecked((byte)-40);
        lowAttribute[0x4DF2] = 5;
        before = lowAttribute.ToArray();
        rejected = false;
        try { EpisodeTwoEquipmentEffectRules.ApplyImmediate(lowAttribute, 4, unchecked((ushort)-10), 8, 0, false); }
        catch (NotSupportedException) { rejected = true; }
        Require(rejected && lowAttribute.AsSpan().SequenceEqual(before), "Unrecovered fatal C2 attribute effect partially changed state.");
        Console.WriteLine("PASS C2 equipment effects: health effect10, raw word effect11, mana effect12, resistance counters35–45, Modifier8 attributes4–7, Amulet of Burden, Shield, Levitation and Detect Monsters expiry match native.");
    }

    static void MatchItemCallback(byte[] data, byte[] item, JsonElement expected, string[]? messages = null)
    {
        MatchField("attack", data.AsSpan(0x0090, 6), expected);
        MatchField("trait", data.AsSpan(0x4E14, 2), expected);
        MatchField("hitModifier", data.AsSpan(0x4E16, 2), expected);
        MatchField("damageModifier", data.AsSpan(0x4E18, 2), expected);
        MatchField("conditionalCount", data.AsSpan(0x4E2C, 2), expected);
        MatchField("conditionalRows", data.AsSpan(0x4E76, 24), expected);
        MatchField("resistances", data.AsSpan(0x4A1E, 6), expected);
        MatchField("monsterSense", data.AsSpan(0x4A48, 2), expected);
        Require((messages ?? []).SequenceEqual(expected.GetProperty("messages").EnumerateArray().Select(message => message.GetString())),
            $"C2 item effect callback messages differ from native (actual [{string.Join(" | ", messages ?? [])}]).");
        Require(Convert.ToHexStringLower(item) == expected.GetProperty("item").GetString(), "C2 item effect list item bytes differ from native.");
    }

    static void MatchMessages(string? actual, JsonElement expected)
    {
        string[] messages = actual is null ? [] : [actual];
        Require(messages.SequenceEqual(expected.EnumerateArray().Select(message => message.GetString())),
            $"C2 immediate effect messages differ from native (actual [{string.Join(" | ", messages)}]).");
    }

    static void MatchFactoryRingSessionEquip(NeImage image, JsonElement factoryRing)
    {
        string constructorPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-generator-oracle.json.gz"));
        using var file = File.OpenRead(constructorPath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument constructor = JsonDocument.Parse(gzip);
        RecoveredEpisodeTwoStartWorld world = EpisodeTwoFloorPickupSelfTest.RestoreWorld(constructor.RootElement);
        var items = new ItemStore(world, image);
        byte[] ring = Convert.FromHexString(factoryRing.GetProperty("itemHex").GetString()!);
        ushort handle = items.Allocate(ring), bag = items.PlayerSlot(13);
        Require(items.Append(bag, handle), "C2 generated-floor factory ring did not fit the bag.");
        var mapHandles = world.ObjectHandles.Values.ToHashSet();
        world = world with { Player = world.Player with { Items = items.Records.Where(pair => !mapHandles.Contains(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value) } };
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult result = session.Equip(handle);
        var equipped = new ItemStore(session.World, image);
        string[] effectMessages = factoryRing.GetProperty("equipped").GetProperty("messages")
            .EnumerateArray().Select(message => message.GetString()!).ToArray();
        Require(equipped.PlayerSlot(12) == handle && result.Messages.Take(effectMessages.Length).SequenceEqual(effectMessages) &&
                result.Messages.ElementAtOrDefault(effectMessages.Length) == "Equipped." &&
                ItemStore.Word(session.World.Player.Data, 0x4A1E) == 1 &&
                ItemStore.Word(session.World.Player.Data, 0x4A20) == 1 &&
                ItemStore.Word(session.World.Player.Data, 0x4A22) == 1 &&
                ItemStore.Word(session.World.Player.Data, 0x4A48) == 1 &&
                session.World.Player.Data[0x4FCE] == 0 &&
                result.Animation is { FrameCentiseconds: 14, Frames.Length: 12 } animation &&
                animation.Frames[0].SequenceEqual(ObjectDetectionRules.AnimationRadii(0)) &&
                animation.Frames[11].SequenceEqual(ObjectDetectionRules.AnimationRadii(11)) &&
                animation.X == session.Snapshot().X * 32 + 16 && animation.Y == session.Snapshot().Y * 32 + 16,
            "C2 generated-floor Equip did not apply factory-ring effects and native status text.");
    }

    static void MatchBurdenSessionEquip(NeImage image, byte[] burdenItem)
    {
        string constructorPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-generator-oracle.json.gz"));
        using var file = File.OpenRead(constructorPath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument constructor = JsonDocument.Parse(gzip);
        RecoveredEpisodeTwoStartWorld world = EpisodeTwoFloorPickupSelfTest.RestoreWorld(constructor.RootElement);
        var items = new ItemStore(world, image);
        byte[] actorList = items.Record(ItemStore.Word(world.Player.Data, 0x4fd2));
        ItemStore.Put(actorList, 0, 0);
        ushort bag = items.PlayerSlot(13), oldAmulet = items.PlayerSlot(10);
        if (oldAmulet != 0)
        {
            items.Remove(items.PlayerHandle, oldAmulet);
            Require(items.Append(bag, oldAmulet), "C2 burden test could not clear its occupied amulet destination.");
        }
        byte[] amulet = burdenItem.ToArray();
        ushort handle = items.Allocate(amulet);
        Require(items.Append(bag, handle), "C2 Amulet of Burden did not fit the captured player bag.");
        uint weight = ItemStore.Read32(items.Record(items.PlayerHandle), 0x0c);
        var mapHandles = world.ObjectHandles.Values.ToHashSet();
        world = world with { Player = world.Player with { Items = items.Records.Where(pair => !mapHandles.Contains(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value) } };
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult equipped = session.Equip(handle, 10);
        var equippedItems = new ItemStore(session.World, image);
        Require(equippedItems.PlayerSlot(10) == handle &&
                ItemStore.Read32(equippedItems.Record(equippedItems.PlayerHandle), 0x0c) == unchecked(weight + 20000) &&
                equipped.Messages.Contains("You feel burdened"),
            "C2 public Amulet of Burden Equip did not apply native effect57 to the player root record.");
        EpisodeTwoItemUseResult removed = session.Unequip(10);
        var removedItems = new ItemStore(session.World, image);
        Require(removedItems.PlayerSlot(10) == 0 &&
                ItemStore.Read32(removedItems.Record(removedItems.PlayerHandle), 0x0c) == weight &&
                removed.Messages.Contains("You feel lighter"),
            "C2 public Amulet of Burden Unequip did not restore the native player root weight.");
    }

    static void MatchScheduledEquipmentSessionEquip(NeImage image, byte[] scheduledItem)
    {
        string constructorPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-generator-oracle.json.gz"));
        using var file = File.OpenRead(constructorPath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument constructor = JsonDocument.Parse(gzip);
        RecoveredEpisodeTwoStartWorld world = EpisodeTwoFloorPickupSelfTest.RestoreWorld(constructor.RootElement);
        var items = new ItemStore(world, image);
        ushort handle = items.Allocate(scheduledItem.ToArray()), bag = items.PlayerSlot(13);
        Require(items.Append(bag, handle), "C2 scheduled-effect item did not fit the captured bag.");
        var mapHandles = world.ObjectHandles.Values.ToHashSet();
        world = world with { Player = world.Player with { Items = items.Records.Where(pair => !mapHandles.Contains(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value) } };
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult result = session.Equip(handle);
        var equipped = new ItemStore(session.World, image);
        byte[] data = session.World.Player.Data;
        Require(equipped.PlayerSlot(12) == handle && result.Messages.Contains("Equipped.") &&
            ItemStore.Word(data, 0x4F1E) == 100 && ItemStore.Word(data, 0x4F20) == 35 &&
            ItemStore.Word(data, 0x4F22) == 0xFFFF && ItemStore.Word(data, 0x4DEC) == 0,
            "C2 session Equip did not insert the native scheduled effect in the current expiry slot.");
    }

    static void MatchRuneQueuedExpiry(NeImage image, JsonElement trace)
    {
        Require(trace.GetProperty("level").GetUInt16() == 2 && trace.GetProperty("nativeReturn").GetInt32() == 0,
            "C2 queued Rune trace left its recovered same-floor level-two branch.");
        RecoveredEpisodeTwoStartWorld world = EpisodeTwoFloorPickupSelfTest.RestoreWorld(trace.GetProperty("before"));
        var items = new ItemStore(world, image);
        string[] messages = PlayerExpiryQueue.AdvanceEpisodeTwo(world.Player.Data, items, 1);
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(world.Player.Data.AsSpan(0, 0x3D0A).SequenceEqual(expectedData.AsSpan(0, 0x3D0A)) &&
                world.Player.Data.AsSpan(0x3D0E, 0x4D5B - 0x3D0E).SequenceEqual(expectedData.AsSpan(0x3D0E, 0x4D5B - 0x3D0E)) &&
                world.Player.Data.AsSpan(0x4D5D, 0x5000 - 0x4D5D).SequenceEqual(expectedData.AsSpan(0x4D5D, 0x5000 - 0x4D5D)) &&
                messages.SequenceEqual(trace.GetProperty("statusCalls").EnumerateArray().Select(entry => entry[1].GetString())) &&
                items.Records.Count == trace.GetProperty("after").GetProperty("allocations").GetArrayLength(),
            "C2 queued Rune expiry state or message differs from native.");
        foreach (JsonElement allocation in trace.GetProperty("after").GetProperty("allocations").EnumerateArray())
        {
            ushort handle = allocation.GetProperty("handle").GetUInt16();
            Require(items.Records.TryGetValue(handle, out byte[]? actual) &&
                    actual.AsSpan().SequenceEqual(Convert.FromHexString(allocation.GetProperty("hex").GetString()!)),
                $"C2 queued Rune expiry record {handle:x4} differs from native.");
        }
    }

    static void MatchEquipmentDayExpiry(NeImage image, JsonElement native, bool unsupported = false)
    {
        string constructorPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-generator-oracle.json.gz"));
        using var file = File.OpenRead(constructorPath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument constructor = JsonDocument.Parse(gzip);
        RecoveredEpisodeTwoStartWorld world = EpisodeTwoFloorPickupSelfTest.RestoreWorld(constructor.RootElement);
        byte[] data = world.Player.Data;
        byte[] nativeBefore = Convert.FromHexString(native.GetProperty("before").GetString()!);
        byte[] nativeAfter = Convert.FromHexString(native.GetProperty("after").GetString()!);
        nativeBefore.AsSpan(0x4D5A, 6).CopyTo(data.AsSpan(0x4D5A));
        nativeBefore.AsSpan(0x4F1E, 10).CopyTo(data.AsSpan(0x4F1E));
        int[] counterOffsets = native.TryGetProperty("counterOffsets", out JsonElement counters)
            ? counters.EnumerateArray().Select(value => value.GetInt32()).ToArray()
            : [native.TryGetProperty("counterOffset", out JsonElement counter) ? counter.GetInt32() : 0x4A1E];
        foreach (int offset in counterOffsets) nativeBefore.AsSpan(offset, 2).CopyTo(data.AsSpan(offset));
        bool slowExpiry = native.TryGetProperty("kind", out JsonElement nativeKind) && nativeKind.GetUInt16() == 64;
        if (slowExpiry) nativeBefore.AsSpan(0x4E1C, 2).CopyTo(data.AsSpan(0x4E1C));
        ItemStore.Put(data, 0x4DEC, 0);
        if (unsupported) ItemStore.Put(data, 0x4F20, 0x7777);
        if (native.TryGetProperty("kind", out JsonElement kind) && kind.GetUInt16() == 93) data[0x00B6] = 1;
        ItemStore.Put(data, 0x4E1A, 100); ItemStore.Put(data, 0x4E1C, 100);
        uint beforeClock = ItemStore.Read32(data, 0x3D0A);
        var items = new ItemStore(world, image);
        byte[] ring = Convert.FromHexString(native.GetProperty("itemHex").GetString()!);
        ushort handle = items.Allocate(ring), bag = items.PlayerSlot(13);
        Require(items.Append(bag, handle), "C2 expiry-test ring did not fit the bag.");
        var mapHandles = world.ObjectHandles.Values.ToHashSet();
        world = world with { Player = world.Player with { Items = items.Records.Where(pair => !mapHandles.Contains(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value) } };
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        if (unsupported)
        {
            byte[] beforeData = session.World.Player.Data.ToArray();
            var beforeItems = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var beforeObjects = session.World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            bool refused = false;
            try { session.Equip(handle); }
            catch (NotSupportedException) { refused = true; }
            Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(beforeData) &&
                    beforeItems.Count == session.World.Player.Items.Count &&
                    beforeItems.All(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? value) && value.AsSpan().SequenceEqual(pair.Value)) &&
                    beforeObjects.Count == session.World.MapObjects.Count &&
                    beforeObjects.All(pair => session.World.MapObjects.TryGetValue(pair.Key, out byte[]? value) && value.AsSpan().SequenceEqual(pair.Value)),
                "C2 unsupported pending expiry did not refuse atomically.");
            return;
        }
        EpisodeTwoItemUseResult result = session.Equip(handle);
        data = session.World.Player.Data;
        string[] nativeMessages = native.GetProperty("statusCalls").EnumerateArray()
            .Select(entry => entry[1].GetString()!).ToArray();
        bool pendingRetained = native.TryGetProperty("remainingHandle", out JsonElement remainingHandle) && remainingHandle.GetUInt16() != 0;
        ushort managedHandle = ItemStore.Word(data, 0x4DEC);
        var finalItems = new ItemStore(session.World, image);
        bool actorsMatch = true;
        if (native.TryGetProperty("actorRecords", out JsonElement actorRecords))
        {
            byte[] actorList = finalItems.Record(ItemStore.Word(data, 0x4FD2));
            ushort actorCount = ItemStore.Word(actorList, 0);
            actorsMatch = actorCount == actorRecords.GetArrayLength() &&
                Enumerable.Range(0, actorCount).All(index =>
                {
                    ushort actorHandle = ItemStore.Word(actorList, 4 + index * 2);
                    JsonElement expected = actorRecords[index];
                    return actorHandle == expected.GetProperty("handle").GetUInt16() &&
                        Convert.ToHexStringLower(finalItems.Record(actorHandle)) == expected.GetProperty("hex").GetString();
                });
        }
        Require(native.GetProperty("nativeReturn").GetInt32() == 1 &&
                ItemStore.Read32(nativeAfter, 0x3D0A) - ItemStore.Read32(nativeBefore, 0x3D0A) == native.GetProperty("elapsed").GetUInt16() &&
                ItemStore.Read32(data, 0x3D0A) - beforeClock == ItemStore.Read32(nativeAfter, 0x3D0A) - ItemStore.Read32(nativeBefore, 0x3D0A) &&
                data.AsSpan(0x4D5A, 6).SequenceEqual(nativeAfter.AsSpan(0x4D5A, 6)) &&
                data.AsSpan(0x4F1E, 10).SequenceEqual(nativeAfter.AsSpan(0x4F1E, 10)) &&
                (!slowExpiry || data.AsSpan(0x4E1C, 2).SequenceEqual(nativeAfter.AsSpan(0x4E1C, 2))) &&
                counterOffsets.All(offset => data.AsSpan(offset, 2).SequenceEqual(nativeAfter.AsSpan(offset, 2))) &&
                (managedHandle != 0) == pendingRetained &&
                (!pendingRetained || Convert.ToHexStringLower(finalItems.Record(managedHandle)) == native.GetProperty("queue").GetString()) &&
                actorsMatch && (!native.TryGetProperty("rng", out JsonElement expectedRng) ||
                    Convert.ToHexStringLower(data.AsSpan(0x4FCA, 4)) == expectedRng.GetString()) &&
                result.Animation is null &&
                result.Messages.SequenceEqual(new[] { "Equipped." }.Concat(nativeMessages)),
            "C2 equipment time differs from native callback and day-expiry scheduler state.");
    }

    static void MatchField(string field, ReadOnlySpan<byte> actual, JsonElement expected) =>
        Require(Convert.ToHexStringLower(actual) == expected.GetProperty(field).GetString(),
            $"C2 item effect list callback field {field} differs from native (actual {Convert.ToHexStringLower(actual)}, expected {expected.GetProperty(field).GetString()}).");

    static TimedEffect ReadTimedEffect(JsonElement expected)
    {
        byte[] bytes = Convert.FromHexString(expected.GetString()!);
        return ReadTimedEffect(bytes, 0);
    }

    static TimedEffect ReadTimedEffect(byte[] bytes, int offset)
    {
        return new(
            System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset)),
            System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset + 2)),
            System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset + 4)),
            System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset + 6)),
            System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset + 8)));
    }

    static void Match(byte[] data, JsonElement expected, params (int Offset, int Length)[] ranges)
    {
        foreach ((int offset, int length) in ranges)
            Require(Convert.ToHexStringLower(data.AsSpan(offset, length)) == expected.GetProperty($"{offset:x4}").GetString(),
                $"C2 equipment effect differs from native state at 0x{offset:x4}.");
    }

    static void MatchRange(byte[] actual, string expectedHex, int length)
    {
        byte[] expected = Convert.FromHexString(expectedHex);
        Require(expected.Length == length && actual.AsSpan(0, length).SequenceEqual(expected),
            "C2 equipment attribute state differs from native 1068:070a/1094.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
