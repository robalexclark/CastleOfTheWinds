using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class HealingItemUseSelfTest
{
    public static void Run(NeImage[] games)
    {
        CheckAnimationRandom();
        CheckVisibleHealingAnimationSession(games[0]);
        CheckRenderedItemContinuation(games[0]);
        CheckRenderedItemContinuation(games[0], recoveryProducer: true);
        CheckOrderedRemoveCurse(games[0]);
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/healing-item-use-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(input);
        var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256) throw new InvalidDataException("Healing item fixture source mismatch.");
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(games[0]), spells = StartingSpellRecovery.ReadTable(games[0]);
        int count = 0;
        foreach (var trace in root.GetProperty("traces").EnumerateArray())
        {
            byte kind = trace.GetProperty("kind").GetByte(); ushort subtype = trace.GetProperty("subtype").GetUInt16(); uint random = trace.GetProperty("factoryRandomBefore").GetUInt32();
            byte[] nativeItem = Convert.FromHexString(trace.GetProperty("itemHex").GetString()!);
            bool hrungnirAmulet = kind == 5 && subtype == 10;
            byte[] item = hrungnirAmulet ? EffectItemFactoryRules.Create(new(6, 10, 5, 8), definitions, ref random) :
                kind == 20 ? Kind20ItemFactoryRules.Create(subtype) : ConsumableItemFactoryRules.Create(new(64, subtype, kind, 0), definitions, spells, ref random);
            if (trace.TryGetProperty("itemValueOverride", out JsonElement itemValueOverride) && itemValueOverride.ValueKind == JsonValueKind.Number)
                BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), itemValueOverride.GetUInt32());
            if (trace.TryGetProperty("knowledgeByte", out JsonElement knowledgeByte) && knowledgeByte.ValueKind == JsonValueKind.Number) item[9] = knowledgeByte.GetByte();
            if (!item.SequenceEqual(nativeItem) || random != trace.GetProperty("factoryRandomAfter").GetUInt32()) throw new InvalidDataException($"Healing item kind{kind} subtype{subtype} factory record/RNG differs from native: managed={Convert.ToHexStringLower(item)}, native={Convert.ToHexStringLower(nativeItem)}.");
            if (knowledgeByte.ValueKind == JsonValueKind.Number)
            {
                var variantSession = new OpeningGameSession(games[0], [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock());
                ushort variantHandle = AttachItem(variantSession, games[0], item.ToArray());
                if (!variantSession.SnapshotBagComposition().Bag.Single(entry => entry.Handle == variantHandle).CanUse)
                    throw new InvalidDataException($"Factory kind{kind}/subtype{subtype} stopped being usable when only its knowledge bit changed.");
            }
            bool restoreAttributes = kind == 1 && subtype == 29 && item.Length == 22 && item[8] == 0x54 && (item[9] & ~2) == 0 &&
                item[10] == 0x11 && item[11] == 0 && BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(12)) == 0x1073 &&
                BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(14)) == 0 && BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(16)) == 1 &&
                BinaryPrimitives.ReadUInt32LittleEndian(item.AsSpan(18)) == 0;
            bool singleAttributeRestore = kind == 1 && subtype is >= 23 and <= 26;
            bool attributePotion = kind == 1 && subtype is >= 34 and <= 41;
            if (kind == 1 && subtype == 29 && !restoreAttributes) throw new InvalidDataException("Potion of Restore Attributes factory record changed.");
            if (restoreAttributes) CheckAttributeRestoreFixture(games[0], trace);
            if (singleAttributeRestore) CheckSingleAttributeRestoreFixture(games[0], trace);
            if (attributePotion) CheckAttributePotionFixture(games[0], trace);
            bool elementalResistanceItem = ResistancePotionRules.TryRead(item, out ushort resistanceEffect);
            string resistanceItemMessage = elementalResistanceItem ? CheckElementalResistanceFixture(games[0], trace, resistanceEffect) : "";
            bool resistanceMixture = ResistancePotionRules.TryReadMixture(item, out ushort strongerResistance, out ushort weakerResistance);
            if (resistanceMixture) CheckResistanceMixtureFixture(games[0], trace, strongerResistance, weakerResistance);
            string[] resistanceMixtureMessages = resistanceMixture ? ResistanceMixtureMessages(games[0], trace, strongerResistance, weakerResistance) : [];
            bool invisibilityPotion = InvisibilityPotionRules.Matches(item);
            if (invisibilityPotion) CheckInvisibilityPotionFixture(games[0], trace);
            bool trueSightPotion = kind == 1 && subtype == 9 && IsTrueSightPotionRecord(item);
            if (trueSightPotion) CheckTrueSightPotionFixture(games[0], trace);
            bool type102Potion = kind == 1 && subtype == 3 && IsType102PotionRecord(item);
            if (type102Potion) CheckType102PotionFixture(games[0], trace);
            bool heroismPotion = kind == 1 && subtype == 14 && IsHeroismPotionRecord(item);
            if (heroismPotion) CheckHeroismPotionFixture(games[0], trace);
            bool speedPotion = kind == 1 && subtype == 15 && IsSpeedPotionRecord(item);
            if (speedPotion) CheckSpeedPotionFixture(games[0], trace);
            bool gainLevelPotion = kind == 1 && subtype == 42 && IsGainLevelPotionRecord(item);
            bool waterPotion = kind == 1 && subtype == 0 && item.Length == 22 && item[0] == 1 && item[1] == 0 &&
                item.AsSpan(2, 6).IndexOfAnyExcept((byte)0) < 0 && item[8] == 0x50 && (item[9] & ~2) == 0 && item[10] == 0x10 && item.AsSpan(11).IndexOfAnyExcept((byte)0) < 0;
            bool healing = HealingItemRules.TryRead(item, out _, out _), resistancePotion = kind == 1 && subtype == 7 && IsBanishingFearPotion(item);
            bool levitationScroll = kind == 2 && subtype == 11 && IsLevitationScroll(item), levitation = kind == 1 && subtype == 1 && IsLevitationPotion(item) || levitationScroll;
            bool manaPotion = ManaRestorationItemRules.TryRead(item, out _, out _), curePoison = CurePoisonItemRules.Matches(item);
            bool parchment = kind == 20 && subtype == 1;
            bool detectObjects = (kind, subtype) is (1, 5) or (2, 7);
            bool detectTraps = (kind, subtype) is (1, 8) or (2, 9);
            bool mapScroll = (kind, subtype) is (2, 18) or (2, 38);
            bool detectMonstersScroll = (kind, subtype) == (2, 8), detectMonsters = (kind, subtype) is (1, 4) or (2, 8);
            bool shieldScroll = item.Length == 22 && kind == 2 && subtype == 4 && item[8] == 0x54 && (item[9] & ~2) == 0 &&
                item[10] == 0x11 && item[11] == 0 && BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(12)) == 0x1069 &&
                BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(14)) == 0 && BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(16)) == 5 &&
                BinaryPrimitives.ReadUInt32LittleEndian(item.AsSpan(18)) == 0;
            bool phaseDoorScroll = kind == 2 && subtype == 6 && IsPhaseDoorScroll(item);
            bool runeReturnScroll = kind == 2 && subtype == 10 && IsRuneOfReturnScroll(item);
            bool learningScroll = kind == 2 && subtype == 1;
            bool supported = healing || resistancePotion || elementalResistanceItem || resistanceMixture || invisibilityPotion || trueSightPotion || type102Potion || heroismPotion || speedPotion || gainLevelPotion || waterPotion || levitation || manaPotion || curePoison || parchment || detectObjects || detectTraps || mapScroll || detectMonsters || shieldScroll || phaseDoorScroll || runeReturnScroll || restoreAttributes || singleAttributeRestore || attributePotion || learningScroll || hrungnirAmulet;
            bool waterStateMatches = true;
            if (waterPotion)
            {
                JsonElement[] changes = trace.GetProperty("waterDataChanges").EnumerateArray().ToArray();
                waterStateMatches = changes.Length == 3 && changes[0][0].GetInt32() == 0x3cfa && changes[0][1].GetInt32() == 1 && changes[0][2].GetInt32() == 101 &&
                    changes[1][0].GetInt32() == 0x3d6c && changes[1][1].GetInt32() == 0 && changes[1][2].GetInt32() == 1 &&
                    changes[2][0].GetInt32() == 0x4c56 && changes[2][1].GetInt32() == 0 && changes[2][2].GetInt32() == 2;
            }
            ushort healthBefore = trace.GetProperty("healthBefore").GetUInt16();
            ushort healed = healing ? HealingItemRules.Heal(item, healthBefore, trace.GetProperty("maximumHealth").GetUInt16()) : healthBefore;
            short manaBefore = trace.GetProperty("manaBefore").GetInt16(), maximumMana = trace.GetProperty("maximumMana").GetInt16();
            bool manaWorked = false;
            short restoredMana = manaPotion ? ManaRestorationItemRules.Restore(item, manaBefore, maximumMana, out manaWorked) : manaBefore;
            uint clockDelta = unchecked(trace.GetProperty("clockAfter").GetUInt32() - trace.GetProperty("clockBefore").GetUInt32());
            ushort expectedClockDelta = ActionCostRules.ScaleRatio(hrungnirAmulet ? 50u : parchment ? 0u : 100u, 100, speedPotion ? (ushort)150 : (ushort)100);
            int knowledgeOffset = (kind == 1 ? 0x3d6c : 0x3d7c) + (subtype >> 3);
            byte knowledgeBefore = trace.GetProperty("knowledgeBefore").GetByte(), knowledgeAfter = trace.GetProperty("knowledgeAfter").GetByte();
            byte expectedKnowledge = parchment || hrungnirAmulet ? knowledgeBefore : (byte)(knowledgeBefore | (1 << (subtype & 7)));
            byte historyBefore = trace.GetProperty("pageHistoryBefore").GetByte(), historyAfter = trace.GetProperty("pageHistoryAfter").GetByte();
            byte flagsBefore = trace.GetProperty("flags4eb7Before").GetByte(), flagsAfter = trace.GetProperty("flags4eb7After").GetByte();
            JsonElement[] storyCalls = trace.GetProperty("storyCalls").EnumerateArray().ToArray();
            bool storyMatches = storyCalls.Length == (parchment || hrungnirAmulet ? 1 : 0) && (parchment
                ? storyCalls[0].GetProperty("mode").GetInt32() == 1 && storyCalls[0].GetProperty("page").GetInt32() == 2 && storyCalls[0].GetProperty("parent").GetInt32() == 0x1234
                : hrungnirAmulet
                    ? storyCalls[0].GetProperty("mode").GetInt32() == 3 && storyCalls[0].GetProperty("page").GetInt32() == 12 && storyCalls[0].GetProperty("parent").GetInt32() == 0x1234 &&
                      Convert.FromHexString(trace.GetProperty("storyHistoryAfterHex").GetString()!)[12] == 1
                    : historyAfter == historyBefore && flagsAfter == flagsBefore);
            ushort resistanceBefore = trace.GetProperty("resistanceBefore").GetUInt16(), resistanceAfter = trace.GetProperty("resistanceAfter").GetUInt16();
            ushort[] resistanceMessages = CombatDataRecovery.ReadResistanceMessages(games[0]);
            int shieldLayersBefore = shieldScroll ? trace.GetProperty("shieldLayersBefore").GetInt32() : 0;
            bool shieldApplies = shieldScroll && shieldLayersBefore < 5;
            JsonElement[] messages = trace.GetProperty("messages").EnumerateArray().ToArray();
            bool spellLearningMatches = true; string spellLearningMessage = "";
            if (learningScroll)
            {
                byte[] table = Convert.FromHexString(trace.GetProperty("spellTableBeforeHex").GetString()!);
                byte[] slotBytes = Convert.FromHexString(trace.GetProperty("learnedSlotsBeforeHex").GetString()!);
                short[] slots = Enumerable.Range(0, 10).Select(i => BinaryPrimitives.ReadInt16LittleEndian(slotBytes.AsSpan(i * 2))).ToArray();
                var learned = SpellLearningRules.Learn(table, slots, BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(16)), trace.GetProperty("playerLevelBefore").GetUInt16());
                byte[] expectedSlots = new byte[20];
                for (int i = 0; i < slots.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(expectedSlots.AsSpan(i * 2), slots[i]);
                spellLearningMatches = learned.NewlyLearned && learned.Message == 0x2a &&
                    table.SequenceEqual(Convert.FromHexString(trace.GetProperty("spellTableAfterHex").GetString()!)) &&
                    expectedSlots.SequenceEqual(Convert.FromHexString(trace.GetProperty("learnedSlotsAfterHex").GetString()!));
                spellLearningMessage = ProgressionTextRecovery.Read(games[0], new(ExperienceCall.LearnMessage, learned.NameId));
            }
            string[] expectedMessages = speedPotion ? [OriginalTextRecovery.Read(games[0], 0x2ba)] : gainLevelPotion
                ? [ProgressionTextRecovery.Read(games[0], new(ExperienceCall.LevelMessage, trace.GetProperty("playerLevelAfter").GetUInt16()))]
                : restoreAttributes || singleAttributeRestore ? messages.Select(message => message.GetProperty("text").GetString()!).ToArray() : attributePotion
                ? [AttributePotionMessage(games[0], trace.GetProperty("attributeIndex").GetInt32(), trace.GetProperty("attributeDelta").GetInt32())] : learningScroll ? [spellLearningMessage] : mapScroll ? [OriginalTextRecovery.Read(games[0], 0x69).Replace("%i", OriginalTextRecovery.Read(games[0], 0x385), StringComparison.Ordinal)] : shieldScroll
                ? [shieldApplies ? OriginalTextRecovery.Read(games[0], 0x69).Replace("%i", OriginalTextRecovery.Read(games[0], 0x36f), StringComparison.Ordinal) : OriginalTextRecovery.Read(games[0], 0x13c)]
                : detectObjects ? [OriginalTextRecovery.Read(games[0], 0x379)] : detectTraps ? [OriginalTextRecovery.Read(games[0], 0x37a)] : levitation
                ? [OriginalTextRecovery.Read(games[0], resistanceMessages[0])] : detectMonsters
                ? [OriginalTextRecovery.Read(games[0], resistanceMessages[3])]
                : resistanceMixture ? resistanceMixtureMessages
                : elementalResistanceItem ? [resistanceItemMessage]
                : healing
                ? [OriginalTextRecovery.Read(games[0], 0x69).Replace("%i", OriginalTextRecovery.Read(games[0], 0x383), StringComparison.Ordinal)]
                : manaPotion && manaWorked
                    ? [OriginalTextRecovery.Read(games[0], 0x69).Replace("%i", OriginalTextRecovery.Read(games[0], 0x3c8), StringComparison.Ordinal)]
                    : manaPotion ? [OriginalTextRecovery.Read(games[0], 0x3d4)]
                    : curePoison ? [OriginalTextRecovery.Read(games[0], 900)]
                : waterPotion ? [OriginalTextRecovery.Read(games[0], 0x13c)] : runeReturnScroll ? [OriginalTextRecovery.Read(games[0], 0x2b3)] : [];
            bool detected = detectObjects || detectTraps;
            int expectedMessageMode = detected || shieldApplies || levitationScroll || elementalResistanceItem && kind == 2 ? 0 : 1;
            bool messagesMatch = messages.Length == expectedMessages.Length && messages.Select((message, index) =>
                message.GetProperty("mode").GetInt32() == expectedMessageMode && message.GetProperty("text").GetString() == expectedMessages[index]).All(match => match);
            bool shieldEffectMatches = !shieldScroll || trace.GetProperty("defenseAfter").GetInt32() == (shieldApplies ? trace.GetProperty("defenseBefore").GetInt32() + 6 : trace.GetProperty("defenseBefore").GetInt32()) &&
                trace.GetProperty("shieldCurrentAfter").GetString() == (shieldApplies ? "0a000300faff00000000" : "e8030300faff00000000") &&
                (shieldApplies ? trace.GetProperty("shieldQueueAfter").GetUInt16() == 0 && trace.GetProperty("shieldQueueHexAfter").ValueKind == JsonValueKind.Null :
                    trace.GetProperty("shieldQueueHexAfter").GetString() == "04000400" + string.Concat(Enumerable.Repeat("e8030300faff00000000", 4)));
            bool monsterExpiryMatches = !detectMonsters && trace.GetProperty("monsterExpiry").ValueKind == JsonValueKind.Null;
            if (detectMonsters)
            {
                JsonElement expiry = trace.GetProperty("monsterExpiry"); JsonElement[] expiryMessages = expiry.GetProperty("messages").EnumerateArray().ToArray();
                monsterExpiryMatches = trace.GetProperty("detectMonstersCounterBefore").GetUInt16() == 0 &&
                    trace.GetProperty("detectMonstersCounterAfter").GetUInt16() == 1 && expiry.GetProperty("counterBefore").GetUInt16() == 1 &&
                    expiry.GetProperty("counterAfter").GetUInt16() == 0 && expiry.GetProperty("currentBefore").GetString() == (detectMonstersScroll ? "0f005d00ffff00000000" : "1e005d00ffff00000000") &&
                    expiry.GetProperty("currentAfter").GetString() == "00005d00ffff00000000" && expiry.GetProperty("queueHandleBefore").GetUInt16() == 0 &&
                    expiry.GetProperty("queueHandleAfter").GetUInt16() == 0 && expiryMessages.Length == 1 &&
                    expiryMessages[0].GetProperty("mode").GetInt32() == 1 &&
                    expiryMessages[0].GetProperty("text").GetString() == OriginalTextRecovery.Read(games[0], resistanceMessages[14]);
            }
            bool levitationExpiryMatches = !levitation && trace.GetProperty("levitationExpiry").ValueKind == JsonValueKind.Null;
            bool resistanceExpiryMatches = elementalResistanceItem || trace.GetProperty("resistanceExpiry").ValueKind == JsonValueKind.Null;
            bool invisibilityExpiryMatches = !invisibilityPotion && trace.GetProperty("invisibilityExpiry").ValueKind == JsonValueKind.Null;
            bool type102ExpiryMatches = !type102Potion && trace.GetProperty("type102Expiry").ValueKind == JsonValueKind.Null;
            bool heroismExpiryMatches = heroismPotion
                ? trace.GetProperty("heroismExpiry").GetProperty("currentBefore").GetString() == "1e003d00ffff00000000" &&
                  trace.GetProperty("heroismExpiry").GetProperty("currentAfter").GetString() == "00003d00ffff00000000" &&
                  trace.GetProperty("heroismExpiry").GetProperty("valueAfter").GetUInt16() == trace.GetProperty("resistanceValuesBefore")[16].GetUInt16() &&
                  trace.GetProperty("heroismExpiry").GetProperty("messages").GetArrayLength() == 0
                : trace.GetProperty("heroismExpiry").ValueKind == JsonValueKind.Null;
            bool speedExpiryMatches = speedPotion
                ? trace.GetProperty("speedInitial").GetInt32() == 100 &&
                  trace.GetProperty("speedExpiry").GetProperty("currentBefore").GetString() == "1e003c00ceff00000000" &&
                  trace.GetProperty("speedExpiry").GetProperty("currentAfter").GetString() == "00003c00ceff00000000" &&
                  trace.GetProperty("speedExpiry").GetProperty("queueHandleBefore").GetUInt16() == 0 &&
                  trace.GetProperty("speedExpiry").GetProperty("queueHandleAfter").GetUInt16() == 0 &&
                  trace.GetProperty("speedExpiry").GetProperty("divisorBefore").GetUInt16() == 150 &&
                  trace.GetProperty("speedExpiry").GetProperty("divisorAfter").GetUInt16() == 100 &&
                  trace.GetProperty("speedExpiry").GetProperty("messages").GetArrayLength() == 1 &&
                  trace.GetProperty("speedExpiry").GetProperty("messages")[0].GetProperty("mode").GetInt32() == 1 &&
                  trace.GetProperty("speedExpiry").GetProperty("messages")[0].GetProperty("text").GetString() == OriginalTextRecovery.Read(games[0], 0x2b9)
                : trace.GetProperty("speedExpiry").ValueKind == JsonValueKind.Null;
            if (type102Potion)
            {
                JsonElement expiry = trace.GetProperty("type102Expiry"); JsonElement[] expiryMessages = expiry.GetProperty("messages").EnumerateArray().ToArray();
                type102ExpiryMatches = expiry.GetProperty("currentBefore").GetString() == "1e006600ffff00000000" &&
                    expiry.GetProperty("currentAfter").GetString() == "00006600ffff00000000" &&
                    expiry.GetProperty("queueHandleBefore").GetUInt16() == 0 && expiry.GetProperty("queueHandleAfter").GetUInt16() == 0 && expiryMessages.Length == 0;
            }
            if (invisibilityPotion)
            {
                short[] values = trace.GetProperty("resistanceValuesBefore").EnumerateArray().Select(value => unchecked((short)value.GetUInt16())).ToArray();
                var applied = ResistanceEffectRules.Apply(71, 1, 0, 1, values, resistanceMessages);
                JsonElement[] useValues = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
                JsonElement expiry = trace.GetProperty("invisibilityExpiry"); JsonElement[] expiredValues = expiry.GetProperty("valuesAfter").EnumerateArray().ToArray();
                var expired = ResistanceEffectRules.Change(18, applied.Value, -1, 1, resistanceMessages);
                JsonElement[] expiryMessages = expiry.GetProperty("messages").EnumerateArray().ToArray();
                invisibilityExpiryMatches = trace.GetProperty("itemHex").GetString() == "010dd007000000005402320047907800ffff000000004710000001000000000000000000000000000000" &&
                    useValues.Length == 22 && useValues.Select((value, index) => unchecked((short)value.GetUInt16()) == values[index]).All(match => match) &&
                    useValues[18].GetUInt16() == unchecked((ushort)applied.Value) &&
                    expiry.GetProperty("currentBefore").GetString() == "1e004700ffff00000000" && expiry.GetProperty("currentAfter").GetString() == "00004700ffff00000000" &&
                    expiry.GetProperty("queueHandleBefore").GetUInt16() == 0 && expiry.GetProperty("queueHandleAfter").GetUInt16() == 0 &&
                    expiryMessages.Length == 0 && expiredValues.Length == 22 &&
                    expiredValues.Select((value, index) => unchecked((short)value.GetUInt16()) == (index == 18 ? expired.Value : (short)0)).All(match => match);
            }
            if (levitation)
            {
                short[] values = trace.GetProperty("resistanceValuesBefore").EnumerateArray().Select(value => unchecked((short)value.GetUInt16())).ToArray();
                var applied = ResistanceEffectRules.Apply(62, 1, 0, 1, values, resistanceMessages);
                ushort expectedCounter = unchecked((ushort)applied.Value);
                ushort[] expectedValues = values.Select(value => unchecked((ushort)value)).ToArray();
                JsonElement[] expectedAfterValues = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
                JsonElement expiry = trace.GetProperty("levitationExpiry"); JsonElement[] expiryMessages = expiry.GetProperty("messages").EnumerateArray().ToArray();
                var expired = ResistanceEffectRules.Change(11, unchecked((short)expectedCounter), -1, 1, resistanceMessages);
                JsonElement[] expiryValues = expiry.GetProperty("valuesAfter").EnumerateArray().ToArray();
                levitationExpiryMatches = trace.GetProperty("levitationCounterBefore").GetUInt16() == 0 &&
                    trace.GetProperty("levitationCounterAfter").GetUInt16() == expectedCounter && expectedValues.Length == expectedAfterValues.Length &&
                    expectedValues.Select((value, index) => value == expectedAfterValues[index].GetUInt16()).All(match => match) &&
                    expiry.GetProperty("counterBefore").GetUInt16() == expectedCounter && expiry.GetProperty("counterAfter").GetUInt16() == unchecked((ushort)expired.Value) &&
                    expiry.GetProperty("currentBefore").GetString() == (levitationScroll ? "0f003e00ffff00000000" : "1e003e00ffff00000000") && expiry.GetProperty("currentAfter").GetString() == "00003e00ffff00000000" &&
                    expiry.GetProperty("queueHandleBefore").GetUInt16() == 0 && expiry.GetProperty("queueHandleAfter").GetUInt16() == 0 && expiryMessages.Length == 1 &&
                    expiryMessages[0].GetProperty("mode").GetInt32() == 1 && expiryMessages[0].GetProperty("text").GetString() == OriginalTextRecovery.Read(games[0], expired.Notice.Message) &&
                    expiryValues.Length == 22 && expiryValues.Select((value, index) => unchecked((short)value.GetUInt16()) == (index == 11 ? expired.Value : (short)0)).All(match => match);
            }
            uint expectedRandom = trace.GetProperty("randomBefore").GetUInt32();
            if (gainLevelPotion)
            {
                expectedRandom = OriginalRandomRules.Next(expectedRandom, 5).State;
                expectedRandom = OriginalRandomRules.Next(expectedRandom, 4).State;
            }
            if (runeReturnScroll) expectedRandom = OriginalRandomRules.Next(expectedRandom, 2).State;
            if (phaseDoorScroll)
                expectedRandom = ItemStore.Read32(Convert.FromHexString(trace.GetProperty("phaseDoor").GetProperty("after").GetProperty("data").GetString()!), 0x4eb2);
            if (detectObjects || detectTraps)
            {
                byte[] detectedMap = Convert.FromHexString(trace.GetProperty("detectionBeforeHex").GetString()!);
                if (detectObjects)
                {
                    ushort[] contents = trace.GetProperty("detectionContents").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    ObjectDetectionRules.Reveal(detectedMap, 2, 1, contents);
                }
                else expectedRandom = ObjectDetectionRules.RevealTraps(detectedMap,
                    trace.GetProperty("detectionWidth").GetInt32(), trace.GetProperty("detectionHeight").GetInt32(),
                    games[0].Data(games[0].Segments[20]), new(trace.GetProperty("detectionPlayerX").GetInt16(), trace.GetProperty("detectionPlayerY").GetInt16()), expectedRandom);
                if (!detectedMap.SequenceEqual(Convert.FromHexString(trace.GetProperty("detectionAfterHex").GetString()!)))
                    throw new InvalidDataException($"Detection item kind{kind} subtype{subtype} map reveal differs from native.");
            }
            bool mapRevealMatches = true;
            if (mapScroll)
            {
                byte[] mapped = Convert.FromHexString(trace.GetProperty("mappingBeforeHex").GetString()!);
                MapMappingRules.Reveal(mapped, trace.GetProperty("mappingWidth").GetInt32(), trace.GetProperty("mappingHeight").GetInt32(),
                    new(trace.GetProperty("mappingPlayerX").GetInt16(), trace.GetProperty("mappingPlayerY").GetInt16()),
                    games[0].Data(games[0].Segments[20]), subtype == 38);
                mapRevealMatches = mapped.SequenceEqual(Convert.FromHexString(trace.GetProperty("mappingAfterHex").GetString()!));
            }
            JsonElement[] animationCalls = trace.GetProperty("animationCalls").EnumerateArray().ToArray();
            bool animationMatches = !(detectTraps || detectMonsters) || animationCalls.Length == 1 && animationCalls[0].GetArrayLength() == 3 &&
                animationCalls[0][0].GetInt32() == 128 && animationCalls[0][1].GetInt32() == trace.GetProperty("detectionPlayerY").GetInt32() * 32 + 16 &&
                animationCalls[0][2].GetInt32() == trace.GetProperty("detectionPlayerX").GetInt32() * 32 + 16;
            bool attributeEffect = restoreAttributes || singleAttributeRestore || attributePotion;
            byte[] attributeAfter = attributeEffect ? Convert.FromHexString(trace.GetProperty("attributesAfterHex").GetString()!) : [];
            bool amuletMutationMatches = true;
            if (hrungnirAmulet)
            {
                byte[] expectedAmulet = nativeItem.ToArray();
                BinaryPrimitives.WriteUInt16LittleEndian(expectedAmulet.AsSpan(12), (ushort)((BinaryPrimitives.ReadUInt16LittleEndian(expectedAmulet.AsSpan(12)) & 0xfc00) | 0x91));
                BinaryPrimitives.WriteUInt16LittleEndian(expectedAmulet.AsSpan(16), 15);
                BinaryPrimitives.WriteUInt16LittleEndian(expectedAmulet.AsSpan(18), 1);
                amuletMutationMatches = expectedAmulet.SequenceEqual(Convert.FromHexString(trace.GetProperty("itemAfterHex").GetString()!)) &&
                    Convert.FromHexString(trace.GetProperty("storyHistoryBeforeHex").GetString()!)[12] == 0 &&
                    Convert.FromHexString(trace.GetProperty("storyHistoryAfterHex").GetString()!)[12] == 1;
                var second = trace.GetProperty("secondActivation");
                byte[] expectedFinalAmulet = expectedAmulet.ToArray();
                expectedFinalAmulet[8] &= 0xfb;
                BinaryPrimitives.WriteUInt16LittleEndian(expectedFinalAmulet.AsSpan(12), (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(expectedFinalAmulet.AsSpan(12)) & 0xfc00));
                BinaryPrimitives.WriteUInt16LittleEndian(expectedFinalAmulet.AsSpan(16), 0);
                BinaryPrimitives.WriteUInt16LittleEndian(expectedFinalAmulet.AsSpan(18), 0);
                BinaryPrimitives.WriteUInt16LittleEndian(expectedFinalAmulet.AsSpan(20), 0);
                JsonElement[] secondStoryCalls = second.GetProperty("storyCalls").EnumerateArray().ToArray();
                byte[] secondHistoryBefore = Convert.FromHexString(second.GetProperty("storyHistoryBeforeHex").GetString()!);
                byte[] secondHistoryAfter = Convert.FromHexString(second.GetProperty("storyHistoryAfterHex").GetString()!);
                ushort secondClockDelta = unchecked((ushort)(second.GetProperty("clockAfter").GetUInt32() - second.GetProperty("clockBefore").GetUInt32()));
                amuletMutationMatches &= Convert.FromHexString(second.GetProperty("itemBeforeHex").GetString()!).SequenceEqual(expectedAmulet) &&
                    Convert.FromHexString(second.GetProperty("itemAfterHex").GetString()!).SequenceEqual(expectedFinalAmulet) &&
                    second.GetProperty("bagCountBefore").GetInt32() == 1 && second.GetProperty("bagCountAfter").GetInt32() == 1 &&
                    !second.GetProperty("itemFreed").GetBoolean() && secondClockDelta == ActionCostRules.ScaleRatio(50, 100, 100) &&
                    second.GetProperty("randomBefore").GetUInt32() == second.GetProperty("randomAfter").GetUInt32() &&
                    secondStoryCalls.Length == 1 && secondStoryCalls[0].GetProperty("mode").GetInt32() == 1 &&
                    secondStoryCalls[0].GetProperty("page").GetInt32() == 15 && secondStoryCalls[0].GetProperty("parent").GetInt32() == 0x1234 &&
                    secondHistoryBefore[15] == 0 && secondHistoryAfter[15] == 1 && second.GetProperty("messages").GetArrayLength() == 0;
            }
            ushort expectedHealthAfter = gainLevelPotion ? trace.GetProperty("healthAfter").GetUInt16() : attributeEffect ? System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(attributeAfter.AsSpan(0x14)) : healed;
            short expectedManaAfter = gainLevelPotion ? trace.GetProperty("manaAfter").GetInt16() : attributeEffect ? System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(attributeAfter.AsSpan(0x18)) : restoredMana;
            short expectedMaximumManaAfter = gainLevelPotion ? trace.GetProperty("maximumManaAfter").GetInt16() : attributeEffect ? System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(attributeAfter.AsSpan(0x1a)) : maximumMana;
            if (gainLevelPotion) CheckGainLevelProgression(trace);
            if (!supported || expectedHealthAfter != trace.GetProperty("healthAfter").GetUInt16() ||
                expectedManaAfter != trace.GetProperty("manaAfter").GetInt16() || expectedMaximumManaAfter != trace.GetProperty("maximumManaAfter").GetInt16() ||
                trace.GetProperty("bagCountBefore").GetInt32() != 1 || trace.GetProperty("bagCountAfter").GetInt32() != (hrungnirAmulet ? 1 : 0) ||
                trace.GetProperty("itemFreed").GetBoolean() == hrungnirAmulet || !amuletMutationMatches || clockDelta != expectedClockDelta ||
                expectedRandom != trace.GetProperty("randomAfter").GetUInt32() || !animationMatches || !mapRevealMatches ||
                trace.GetProperty("knowledgeOffset").GetInt32() != knowledgeOffset ||
                knowledgeAfter != expectedKnowledge ||
                historyAfter != (parchment ? (byte)1 : historyBefore) || flagsAfter != (parchment ? (byte)(flagsBefore | 8) : flagsBefore) || !storyMatches ||
                resistanceAfter != (resistancePotion ? (ushort)0 : resistanceBefore) || resistancePotion && resistanceBefore == 0 || !monsterExpiryMatches || !levitationExpiryMatches || !resistanceExpiryMatches || !invisibilityExpiryMatches || !type102ExpiryMatches || !heroismExpiryMatches || !speedExpiryMatches || !shieldEffectMatches ||
                trace.GetProperty("messageCount").GetInt32() != expectedMessages.Length || !messagesMatch || !spellLearningMatches || !waterStateMatches)
                throw new InvalidDataException($"Consumable use kind{kind} subtype{subtype} differs from native: supported={supported}, messages={messagesMatch} ({string.Join("/", expectedMessages)} vs {string.Join("/", messages.Select(message => message.GetProperty("text").GetString()))}), map={mapRevealMatches}, health={healed}/{trace.GetProperty("healthAfter").GetUInt16()}, mana={restoredMana}/{trace.GetProperty("manaAfter").GetInt16()}, bag={trace.GetProperty("bagCountBefore").GetInt32()}->{trace.GetProperty("bagCountAfter").GetInt32()}, freed={trace.GetProperty("itemFreed").GetBoolean()}, time={clockDelta}, rng={trace.GetProperty("randomBefore").GetUInt32()}->{trace.GetProperty("randomAfter").GetUInt32()}.");
            count++;
            if (curePoison)
            {
                CheckTimedList(games[0], trace, "slow", TimedDamageQueue.SlowPointer);
                CheckTimedList(games[0], trace, "fast", TimedDamageQueue.FastPointer);
            }
        }
        if (count != 172) throw new InvalidDataException("Consumable, elemental resistance scroll, Phase Door scroll, parchment, Hrungnir amulet, Speed, knowledge-flag variants, resistance mixtures and property-based item cases are missing.");
        CheckWaterPotionSession(games[0], definitions, spells, root);
        CheckPhaseDoorScrollSession(games[0], definitions, spells, root);
        CheckPhaseDoorScrollKnowledgeVariant(games[0], definitions, spells, root);
        CheckGeneratedPhaseDoorScrollSessions(games[0], definitions, spells);
        CheckAttributeRestoreSession(games[0], definitions, spells, root);
        CheckSingleAttributeRestoreSession(games[0], definitions, spells, root);
        CheckAttributePotionSession(games[0], definitions, spells, root);
        CheckElementalResistanceSession(games[0], definitions, spells, root);
        CheckResistanceMixtureSession(games[0], definitions, spells, root);
        CheckInvisibilityPotionSession(games[0], definitions, spells, root);
        CheckTrueSightPotionSession(games[0], definitions, spells, root);
        CheckHeroismPotionSession(games[0], definitions, spells, root);
        CheckHeroismValueVariantSession(games[0], definitions, spells, root);
        CheckSpeedPotionSession(games[0], definitions, spells, root);
        CheckGainLevelSession(games[0], definitions, spells, root);
        CheckGainLevelValueVariantSession(games[0], definitions, spells, root);
        CheckHrungnirAmuletValueVariant(games[0], definitions);
        byte[] unsupported = Convert.FromHexString(root.GetProperty("traces")[0].GetProperty("itemHex").GetString()!);
        foreach (Action<byte[]> mutate in new Action<byte[]>[] { raw => raw[0] = 2, raw => raw[1] = 3, raw => raw[8] &= 0x3f, raw => raw[10] = 0x12, raw => raw[14] = 0x50, raw => raw[16] = 0xff })
        {
            byte[] changed = unsupported.ToArray(); mutate(changed);
            if (HealingItemRules.TryRead(changed, out _, out _)) throw new InvalidDataException("An unrecovered item action was admitted as healing.");
        }
        byte[] manaRecord = Convert.FromHexString(root.GetProperty("traces").EnumerateArray().First(trace => trace.GetProperty("kind").GetByte() == 1 && trace.GetProperty("subtype").GetUInt16() == 12).GetProperty("itemHex").GetString()!);
        foreach (Action<byte[]> mutate in new Action<byte[]>[] { raw => raw[1] = 13, raw => raw[10] = 0x12, raw => raw[12] = 0, raw => raw[13] = 0, raw => raw[16]++ })
        {
            byte[] changed = manaRecord.ToArray(); mutate(changed);
            if (ManaRestorationItemRules.TryRead(changed, out _, out _)) throw new InvalidDataException("An unrecovered item action was admitted as mana restoration.");
        }
        var malformedPoisonSession = new OpeningGameSession(games[0], [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock());
        foreach (var (poisonKind, poisonSubtype) in new[] { ((byte)1, (ushort)11), ((byte)2, (ushort)15) })
        {
            byte[] poisonRecord = Convert.FromHexString(root.GetProperty("traces").EnumerateArray().First(trace =>
                trace.GetProperty("kind").GetByte() == poisonKind && trace.GetProperty("subtype").GetUInt16() == poisonSubtype).GetProperty("itemHex").GetString()!);
            foreach (Action<byte[]> mutate in new Action<byte[]>[] { raw => raw[1]++, raw => raw[2]++, raw => raw[10] = 0x12, raw => raw[12] = 0, raw => raw[16]++ })
            {
                byte[] changed = poisonRecord.ToArray(); mutate(changed);
                if (CurePoisonItemRules.Matches(changed)) throw new InvalidDataException("An unrecovered item action was admitted as poison cure.");
            }
            byte[] malformedPoison = poisonRecord.ToArray(); malformedPoison[2]++;
            CheckSupportedPropertyVariant(games[0], malformedPoison); ItemStore.Put(malformedPoison,12,0x13fe); CheckSupportedPropertyVariant(games[0], malformedPoison); ItemStore.Put(malformedPoison,12,0x1069);
            bool recoveredProducer = WorldEffectQueue.TryMapRecoveryProducer(new TimedEffect(0,105,ItemStore.Word(malformedPoison,16),0,0), out _) ||
                WorldEffectQueue.TryMapDetectionProducer(new TimedEffect(0,105,ItemStore.Word(malformedPoison,16),0,0),out _);
            if (recoveredProducer) { CheckSupportedPropertyVariant(games[0], malformedPoison); ItemStore.Put(malformedPoison,16,10); }
            ushort malformedPoisonHandle = AttachItem(malformedPoisonSession, games[0], malformedPoison);
            if (recoveredProducer) CheckIdentifyVariant(malformedPoisonSession, malformedPoisonHandle);
            else
            {
                if (malformedPoisonSession.SnapshotBagComposition().Bag.Single(item => item.Handle == malformedPoisonHandle).CanUse)
                    throw new InvalidDataException("A modified poison-cure record was admitted for use.");
                byte[] poisonGuardedData = malformedPoisonSession.Data.ToArray(); var poisonGuardedRecords = malformedPoisonSession.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()); bool poisonRefused = false;
                try { UseComponentItem(malformedPoisonSession, malformedPoisonHandle); }
                catch (NotSupportedException error) when (error.Message == "This item-use effect is still being reconstructed.") { poisonRefused = true; }
                if (!poisonRefused || !malformedPoisonSession.Data.SequenceEqual(poisonGuardedData) || malformedPoisonSession.ItemRecords.Count != poisonGuardedRecords.Count ||
                    poisonGuardedRecords.Any(pair => !malformedPoisonSession.ItemRecords.TryGetValue(pair.Key, out var raw) || !raw.SequenceEqual(pair.Value)))
                    throw new InvalidDataException("Modified poison-cure use did not refuse before changing game state.");
            }
        }
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint sessionRandom = 0;
        byte[] sessionItem = ConsumableItemFactoryRules.Create(new(64, 31, 2, 0), definitions, spells, ref sessionRandom);
        ushort handle = AttachItem(session, games[0], sessionItem), duplicate = AttachItem(session, games[0], sessionItem.ToArray()); var before = session.SnapshotBagComposition();
        uint expectedSessionRandom = ItemStore.Word(session.Data, 0xb6) != 0 && session.Data[0x4eb6] == 1
            ? HealingItemAnimationRules.AdvanceRandom(0, OneBatchClock()) : 0;
        byte sessionKnowledgeBefore = session.Data[0x3d7c + (31 >> 3)];
        var used = UseComponentItem(session, handle);
        if (!before.Bag.Single(item => item.Handle == handle).CanUse || before.Health != before.MaximumHealth || used.Health != before.Health ||
            before.Bag.Single(item => item.Handle == duplicate).Name != "A Scroll" ||
            used.Bag.Single(item => item.Handle == duplicate).Name != "Scroll of Heal Medium Wounds" ||
            session.Data[0x3d7c + (31 >> 3)] != (byte)(sessionKnowledgeBefore | 0x80) ||
            used.Clock - before.Clock != ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)) ||
            !used.Message.StartsWith("You feel healthier!", StringComparison.Ordinal) || used.Bag.Any(item => item.Handle == handle) ||
            session.ItemRecords.ContainsKey(handle) || ItemStore.Read32(session.Data, 0x4eb2) != expectedSessionRandom)
            throw new InvalidDataException("Opening session healing-scroll use or global subtype identification differs from native.");
        byte[] type102Item = ConsumableItemFactoryRules.Create(new(64, 3, 1, 0), definitions, spells, ref sessionRandom);
        BinaryPrimitives.WriteUInt32LittleEndian(type102Item.AsSpan(2), 0x12345678);
        ushort type102Handle = AttachItem(session, games[0], type102Item); var type102Before = session.SnapshotBagComposition();
        byte type102KnowledgeBefore = session.Data[0x3d6c]; uint type102RandomBefore = ItemStore.Read32(session.Data, 0x4eb2);
        var type102Used = UseComponentItem(session, type102Handle);
        if (!type102Before.Bag.Single(entry => entry.Handle == type102Handle).CanUse || type102Used.Message.Length != 0 || type102Used.Health != type102Before.Health ||
            session.Data[0x3d6c] != (byte)(type102KnowledgeBefore | 8) ||
            !session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString("1e006600ffff00000000")) || ItemStore.Word(session.Data, 0x4ce6) != 0 ||
            type102Used.Clock - type102Before.Clock != ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)) ||
            ItemStore.Read32(session.Data, 0x4eb2) != type102RandomBefore || type102Used.Bag.Any(entry => entry.Handle == type102Handle) || session.ItemRecords.ContainsKey(type102Handle))
            throw new InvalidDataException("Opening session type-102 potion use differs from native timer, identification, time or consumption.");
        byte[] malformedType102 = type102Item.ToArray(); malformedType102[14]++;
        CheckSupportedPropertyVariant(games[0], malformedType102);
        byte[] malformedDetection = Convert.FromHexString(root.GetProperty("traces").EnumerateArray().First(trace => trace.GetProperty("kind").GetByte() == 1 && trace.GetProperty("subtype").GetUInt16() == 5).GetProperty("itemHex").GetString()!);
        malformedDetection[16]++;
        CheckSupportedPropertyVariant(games[0], malformedDetection);
        byte[] guardedData = session.Data.ToArray(); var guardedRecords = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()); bool refused = false;
        foreach (var (trapKind, trapSubtype) in new[] { ((byte)1, (ushort)8), ((byte)2, (ushort)9) })
        {
            byte[] malformedTrap = Convert.FromHexString(root.GetProperty("traces").EnumerateArray().First(trace =>
                trace.GetProperty("kind").GetByte() == trapKind && trace.GetProperty("subtype").GetUInt16() == trapSubtype).GetProperty("itemHex").GetString()!);
            malformedTrap[16]++;
            if (trapKind == 1) { CheckSupportedPropertyVariant(games[0], malformedTrap); continue; }
            ushort malformedTrapHandle = AttachItem(session, games[0], malformedTrap);
            CheckIdentifyVariant(session, malformedTrapHandle);
        }
        foreach (var (monsterKind, monsterSubtype) in new[] { ((byte)1, (ushort)4), ((byte)2, (ushort)8) })
        {
            byte[] malformedMonster = Convert.FromHexString(root.GetProperty("traces").EnumerateArray().First(trace =>
                trace.GetProperty("kind").GetByte() == monsterKind && trace.GetProperty("subtype").GetUInt16() == monsterSubtype).GetProperty("itemHex").GetString()!);
            malformedMonster[16]++;
            if (monsterKind == 1) { CheckSupportedPropertyVariant(games[0], malformedMonster); continue; }
            CheckSupportedPropertyVariant(games[0], malformedMonster); // SAME105/8→9 input is the recovered trap producer.
            ItemStore.Put(malformedMonster,16,5);
            CheckSupportedPropertyVariant(games[0], malformedMonster); // Preserve the former Shield negative as positive.
            ItemStore.Put(malformedMonster,16,4);
            CheckSupportedPropertyVariant(games[0], malformedMonster); // Preserve the exact former Phase Door refusal as positive.
            ItemStore.Put(malformedMonster,16,25);
            CheckSupportedPropertyVariant(games[0], malformedMonster); // Preserve the former Teleport refusal as positive.
            ItemStore.Put(malformedMonster,12,0x108f); ItemStore.Put(malformedMonster,16,0);
            CheckSupportedPropertyVariant(games[0], malformedMonster); // Preserve the former sleep refusal as a positive.
            ItemStore.Put(malformedMonster,12,0x1090);
            CheckSupportedPropertyVariant(games[0], malformedMonster); // The native144 callback is an unconditional no-op.
            ItemStore.Put(malformedMonster,12,0x9069);ItemStore.Put(malformedMonster,14,120);
            CheckSupportedPropertyVariant(games[0],malformedMonster);
            ItemStore.Put(malformedMonster,16,32);
            CheckSupportedPropertyVariant(games[0],malformedMonster); // Preserve the recovered Create Traps input.
            ItemStore.Put(malformedMonster,16,31);
            CheckSupportedPropertyVariant(games[0],malformedMonster); // Preserve the recovered target input.
            ItemStore.Put(malformedMonster,16,36); // Spell-table alias remains unrecovered.
            ushort malformedMonsterHandle = AttachItem(session, games[0], malformedMonster);
            if (session.SnapshotBagComposition().Bag.Single(item => item.Handle == malformedMonsterHandle).CanUse)
                throw new InvalidDataException("Unrecovered scheduled spell-table alias was admitted for use.");
            guardedData = session.Data.ToArray(); guardedRecords = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()); refused = false;
            try { UseComponentItem(session, malformedMonsterHandle); }
            catch (NotSupportedException error) when (error.Message == "This item-use effect is still being reconstructed.") { refused = true; }
            if (!refused || !session.Data.SequenceEqual(guardedData) || session.ItemRecords.Count != guardedRecords.Count ||
                guardedRecords.Any(pair => !session.ItemRecords.TryGetValue(pair.Key, out var raw) || !raw.SequenceEqual(pair.Value)))
                throw new InvalidDataException("Scheduled spell-table alias did not refuse before changing game state.");
        }
        foreach (var (levitationKind, levitationSubtype) in new[] { ((byte)1, (ushort)1), ((byte)2, (ushort)11) })
        {
            byte[] malformedLevitation = Convert.FromHexString(root.GetProperty("traces").EnumerateArray().First(trace =>
                trace.GetProperty("kind").GetByte() == levitationKind && trace.GetProperty("subtype").GetUInt16() == levitationSubtype).GetProperty("itemHex").GetString()!);
            malformedLevitation[16]++;
            if (levitationKind == 1) { CheckSupportedPropertyVariant(games[0], malformedLevitation); continue; }
            CheckSupportedPropertyVariant(games[0], malformedLevitation); // Original11+1 is the now-recovered cure producer12.
            ItemStore.Put(malformedLevitation,16,10);
            ushort malformedLevitationHandle = AttachItem(session, games[0], malformedLevitation);
            CheckIdentifyVariant(session, malformedLevitationHandle);
        }
        byte[] modifiedParchment = Kind20ItemFactoryRules.Create(1); modifiedParchment[14] ^= 1;
        CheckSupportedPropertyVariant(games[0], modifiedParchment, rawCost: 0); // Native immediate91 ignores the duration word.
        byte[] propertyParchment = Kind20ItemFactoryRules.Create(1); Array.Resize(ref propertyParchment, 32);
        propertyParchment[10] = 0x21; propertyParchment[31] = 0xa5;
        ushort propertyHandle = AttachItem(session, games[0], propertyParchment);
        if (!session.SnapshotBagComposition().Bag.Single(item => item.Handle == propertyHandle).CanUse)
            throw new InvalidDataException("A parchment with the recovered effect properties and expanded storage was refused.");
        CheckLevitationScrollSession(games[0], definitions, spells);
        CheckDetectMonstersScrollSession(games[0], definitions, spells, root);
        CheckPoisonScrollSession(games[0], definitions, spells);
        var cureSession = new OpeningGameSession(games[0], [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint cureRandom = 0;
        byte[] cureItem = ConsumableItemFactoryRules.Create(new(64, 7, 1, 0), definitions, spells, ref cureRandom);
        ushort cureHandle = AttachItem(cureSession, games[0], cureItem), cureDuplicate = AttachItem(cureSession, games[0], cureItem.ToArray()); var cureBefore = cureSession.SnapshotBagComposition();
        var cured = UseComponentItem(cureSession, cureHandle);
        if (!cureBefore.Bag.Single(item => item.Handle == cureHandle).CanUse || cured.Health != cureBefore.Health ||
            ItemStore.Word(cureSession.Data, 0x4934) != 0 ||
            cureBefore.Bag.Single(item => item.Handle == cureDuplicate).Name != "A Potion" ||
            cured.Bag.Single(item => item.Handle == cureDuplicate).Name != "Potion of Banishing Fear" ||
            cured.Clock - cureBefore.Clock != ActionCostRules.ScaleRatio(100, ItemStore.Word(cureSession.Data, 0x4d16), ItemStore.Word(cureSession.Data, 0x4d14)) ||
            cured.Message.Length != 0 || cured.Bag.Any(item => item.Handle == cureHandle) || cureSession.ItemRecords.ContainsKey(cureHandle) ||
            ItemStore.Read32(cureSession.Data, 0x4eb2) != 0)
            throw new InvalidDataException("Opening session type-101 potion use differs from native resistance removal and identification.");
        var levitationSession = new OpeningGameSession(games[0], [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint levitationRandom = 0;
        byte[] levitationItem = ConsumableItemFactoryRules.Create(new(64, 1, 1, 0), definitions, spells, ref levitationRandom);
        BinaryPrimitives.WriteUInt32LittleEndian(levitationItem.AsSpan(2), 0x12345678);
        ushort levitationHandle = AttachItem(levitationSession, games[0], levitationItem), levitationDuplicate = AttachItem(levitationSession, games[0], levitationItem.ToArray());
        var levitationBefore = levitationSession.SnapshotBagComposition(); byte levitationKnowledge = levitationSession.Data[0x3d6c];
        var levitated = UseComponentItem(levitationSession, levitationHandle);
        string knownLevitationName = TableItemNameRecovery.ReadBaseName(games[0], levitationSession.ItemRecords[levitationDuplicate], levitationSession.Data);
        var levitationStart = ResistanceEffectRules.Change(11, 0, 1, 1, CombatDataRecovery.ReadResistanceMessages(games[0]));
        if (!levitationBefore.Bag.Single(item => item.Handle == levitationHandle).CanUse ||
            levitationBefore.Bag.Single(item => item.Handle == levitationDuplicate).Name != "A Potion" ||
            levitated.Bag.Single(item => item.Handle == levitationDuplicate).Name != knownLevitationName ||
            levitationSession.Data[0x3d6c] != (byte)(levitationKnowledge | 2) ||
            ItemStore.Word(levitationSession.Data, 0x492e) != unchecked((ushort)levitationStart.Value) ||
            !levitationSession.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString("1e003e00ffff00000000")) || ItemStore.Word(levitationSession.Data, 0x4ce6) != 0 ||
            levitated.Message != OriginalTextRecovery.Read(games[0], levitationStart.Notice.Message) ||
            levitated.Clock - levitationBefore.Clock != ActionCostRules.ScaleRatio(100, ItemStore.Word(levitationSession.Data, 0x4d16), ItemStore.Word(levitationSession.Data, 0x4d14)) ||
            levitated.Bag.Any(item => item.Handle == levitationHandle) || levitationSession.ItemRecords.ContainsKey(levitationHandle) ||
            ItemStore.Read32(levitationSession.Data, 0x4eb2) != 0)
            throw new InvalidDataException("Opening session Levitation use differs from native effect, expiry, identification, time or consumption.");
        foreach (ushort subtype in new ushort[] { 12, 17, 28 })
        {
            var manaSession = new OpeningGameSession(games[0], [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint manaRandom = 0;
            byte[] manaItem = ConsumableItemFactoryRules.Create(new(64, subtype, 1, 0), definitions, spells, ref manaRandom);
            ushort manaHandle = AttachItem(manaSession, games[0], manaItem), manaDuplicate = AttachItem(manaSession, games[0], manaItem.ToArray()); var manaBeforeSnapshot = manaSession.SnapshotBagComposition();
            short expectedMana = ManaRestorationItemRules.Restore(manaItem, manaBeforeSnapshot.Mana, manaBeforeSnapshot.MaximumMana, out bool sessionManaWorked);
            string expectedManaMessage = sessionManaWorked
                ? OriginalTextRecovery.Read(games[0], 0x69).Replace("%i", OriginalTextRecovery.Read(games[0], 0x3c8), StringComparison.Ordinal)
                : OriginalTextRecovery.Read(games[0], 0x3d4);
            int knowledgeOffset = 0x3d6c + (subtype >> 3); byte manaKnowledgeBefore = manaSession.Data[knowledgeOffset];
            uint expectedManaRandom = ItemStore.Word(manaSession.Data, 0xb6) != 0 && manaSession.Data[0x4eb6] == 1
                ? HealingItemAnimationRules.AdvanceRandom(0, OneBatchClock()) : 0;
            var restored = UseComponentItem(manaSession, manaHandle);
            string identifiedManaName = TableItemNameRecovery.ReadBaseName(games[0], manaSession.ItemRecords[manaDuplicate], manaSession.Data);
            if (!manaBeforeSnapshot.Bag.Single(item => item.Handle == manaHandle).CanUse || restored.Mana != expectedMana || restored.Message != expectedManaMessage ||
                manaBeforeSnapshot.Bag.Single(item => item.Handle == manaDuplicate).Name != "A Potion" ||
                restored.Bag.Single(item => item.Handle == manaDuplicate).Name != identifiedManaName ||
                manaSession.Data[knowledgeOffset] != (byte)(manaKnowledgeBefore | (1 << (subtype & 7))) ||
                restored.Clock - manaBeforeSnapshot.Clock != ActionCostRules.ScaleRatio(100, ItemStore.Word(manaSession.Data, 0x4d16), ItemStore.Word(manaSession.Data, 0x4d14)) ||
                restored.Bag.Any(item => item.Handle == manaHandle) || manaSession.ItemRecords.ContainsKey(manaHandle) ||
                ItemStore.Read32(manaSession.Data, 0x4eb2) != expectedManaRandom)
                throw new InvalidDataException($"Opening session subtype{subtype} mana potion use differs from native effect 114 and shared subtype identification.");
        }
        var poisonSession = new OpeningGameSession(games[0], [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint poisonRandom = 0;
        byte[] poisonItem = ConsumableItemFactoryRules.Create(new(64, 11, 1, 0), definitions, spells, ref poisonRandom);
        poisonItem[9] = 0;
        ushort poisonHandle = AttachItem(poisonSession, games[0], poisonItem), poisonDuplicate = AttachItem(poisonSession, games[0], poisonItem.ToArray()); var poisonBefore = poisonSession.SnapshotBagComposition();
        byte poisonKnowledgeBefore = poisonSession.Data[0x3d6c + (11 >> 3)];
        uint expectedPoisonRandom = ItemStore.Word(poisonSession.Data, 0xb6) != 0 && poisonSession.Data[0x4eb6] == 1
            ? HealingItemAnimationRules.AdvanceRandom(0, OneBatchClock()) : 0;
        var curedPoison = UseComponentItem(poisonSession, poisonHandle);
        if (!poisonBefore.Bag.Single(item => item.Handle == poisonHandle).CanUse ||
            poisonBefore.Bag.Single(item => item.Handle == poisonDuplicate).Name != "A Potion" ||
            curedPoison.Bag.Single(item => item.Handle == poisonDuplicate).Name != TableItemNameRecovery.ReadBaseName(games[0], poisonSession.ItemRecords[poisonDuplicate], poisonSession.Data) ||
            poisonSession.Data[0x3d6c + (11 >> 3)] != (byte)(poisonKnowledgeBefore | (1 << (11 & 7))) ||
            curedPoison.Message != OriginalTextRecovery.Read(games[0], 900) || curedPoison.Clock - poisonBefore.Clock != ActionCostRules.ScaleRatio(100, ItemStore.Word(poisonSession.Data, 0x4d16), ItemStore.Word(poisonSession.Data, 0x4d14)) ||
            curedPoison.Bag.Any(item => item.Handle == poisonHandle) || poisonSession.ItemRecords.ContainsKey(poisonHandle) ||
            ItemStore.Read32(poisonSession.Data, 0x4eb2) != expectedPoisonRandom)
            throw new InvalidDataException("Opening session subtype-11 poison cure differs from native effect 120 and timed-list removal.");
        var parchmentSession = new OpeningGameSession(games[0], [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock());
        ushort parchmentHandle = AttachItem(parchmentSession, games[0], Kind20ItemFactoryRules.Create(1)); var parchmentBefore = parchmentSession.SnapshotBagComposition();
        byte parchmentHistoryBefore = parchmentSession.Data[0x4d30], parchmentFlagsBefore = parchmentSession.Data[0x4eb7], parchmentKnowledgeBefore = parchmentSession.Data[0x3d7c];
        uint parchmentRandomBefore = ItemStore.Read32(parchmentSession.Data, 0x4eb2);
        var parchmentUsed = UseComponentItem(parchmentSession, parchmentHandle);
        if (!parchmentBefore.Bag.Single(item => item.Handle == parchmentHandle).CanUse || parchmentUsed.Story?.Id != 2 ||
            parchmentUsed.Story.Text != StoryTextRecovery.Read(games[0], 2, false) || parchmentUsed.Message.Length != 0 ||
            parchmentSession.Data[0x4d30] != 1 || parchmentSession.Data[0x4eb7] != (byte)(parchmentFlagsBefore | 8) ||
            parchmentSession.Data[0x3d7c] != parchmentKnowledgeBefore || parchmentUsed.Clock - parchmentBefore.Clock != 1 ||
            ItemStore.Read32(parchmentSession.Data, 0x4eb2) != parchmentRandomBefore ||
            parchmentUsed.Bag.Any(item => item.Handle == parchmentHandle) || parchmentSession.ItemRecords.ContainsKey(parchmentHandle) ||
            parchmentSession.CloseStory().Story is not null)
            throw new InvalidDataException("Level-six parchment use differs from native page, history, flag, consumption or one-unit time behavior.");
        if (parchmentHistoryBefore != 0) throw new InvalidDataException("Parchment story history did not begin clear.");
        var amuletSession = new OpeningGameSession(games[0], [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint amuletRandom = 0;
        byte[] amulet = EffectItemFactoryRules.Create(new(6, 10, 5, 8), definitions, ref amuletRandom);
        ushort amuletHandle = AttachItem(amuletSession, games[0], amulet); var amuletBefore = amuletSession.SnapshotBagComposition();
        uint amuletRandomBefore = ItemStore.Read32(amuletSession.Data, 0x4eb2);
        var amuletTrace = root.GetProperty("traces").EnumerateArray().Single(trace =>
            trace.GetProperty("kind").GetByte() == 5 && trace.GetProperty("subtype").GetUInt16() == 10 &&
            !trace.TryGetProperty("branchId", out _));
        var amuletUsed = UseComponentItem(amuletSession, amuletHandle); byte[] amuletAfterRecord = amuletSession.ItemRecords[amuletHandle];
        byte[] nativeAmuletAfter = Convert.FromHexString(amuletTrace.GetProperty("itemAfterHex").GetString()!);
        if (!amuletBefore.Bag.Single(item => item.Handle == amuletHandle).CanUse || amuletBefore.Bag.Single(item => item.Handle == amuletHandle).Name != TableItemNameRecovery.ReadBaseName(games[0], amulet, amuletSession.Data) ||
            amuletUsed.Story?.Id != 12 || amuletUsed.Story.Text != StoryTextRecovery.Read(games[0], 12, false) || amuletUsed.Message.Length != 0 ||
            amuletSession.Data[0x4d3a] != 1 || !amuletAfterRecord.SequenceEqual(nativeAmuletAfter) ||
            amuletUsed.Clock - amuletBefore.Clock != ActionCostRules.ScaleRatio(50, ItemStore.Word(amuletSession.Data, 0x4d16), ItemStore.Word(amuletSession.Data, 0x4d14)) ||
            ItemStore.Read32(amuletSession.Data, 0x4eb2) != amuletRandomBefore || amuletUsed.Bag.All(item => item.Handle != amuletHandle))
            throw new InvalidDataException("Hrungnir amulet activation differs from native page12, history, transformed effect, retention or time behavior.");
        var page13 = amuletSession.CloseStory(); var page14 = amuletSession.CloseStory(); var firstWindowClosed = amuletSession.CloseStory();
        if (page13.Story?.Id != 13 || page13.Story.Text != StoryTextRecovery.Read(games[0], 13, false) ||
            page14.Story?.Id != 14 || page14.Story.Text != StoryTextRecovery.Read(games[0], 14, false) || firstWindowClosed.Story is not null)
            throw new InvalidDataException("Hrungnir's native page12 window did not advance through pages13 and14.");
        byte[] sessionFinalAmulet = Convert.FromHexString(amuletTrace.GetProperty("secondActivation").GetProperty("itemAfterHex").GetString()!);
        var secondAmuletUsed = UseComponentItem(amuletSession, amuletHandle);
        if (secondAmuletUsed.Story?.Id != 15 || secondAmuletUsed.Story.Text != StoryTextRecovery.Read(games[0], 15, false) ||
            secondAmuletUsed.Clock - firstWindowClosed.Clock != ActionCostRules.ScaleRatio(50, ItemStore.Word(amuletSession.Data, 0x4d16), ItemStore.Word(amuletSession.Data, 0x4d14)) ||
            amuletSession.Data[0x4d3d] != 1 || !amuletSession.ItemRecords[amuletHandle].SequenceEqual(sessionFinalAmulet) ||
            secondAmuletUsed.Bag.All(item => item.Handle != amuletHandle))
            throw new InvalidDataException("Hrungnir's second amulet activation differs from native page15, final effect mutation, retention or time behavior.");
        var finalPageClose = amuletSession.CloseStory();
        if (finalPageClose.Story is not null || finalPageClose.Ending?.Phase != "save" || (amuletSession.Data[0x4eb7] & 1) == 0 ||
            (amuletSession.Data[0x4d1a] & 2) == 0)
            throw new InvalidDataException("Closing Hrungnir's final page did not prepare the native Save As state.");
        byte[] page15Save = amuletSession.EncodeApplicationSave();
        var importedWinner = EpisodeTwoPartOneImportRecovery.Create(games[0], games[1], page15Save);
        if ((page15Save[178] & 2) == 0 || (importedWinner.Player.Data[0x4e20] & 2) == 0)
            throw new InvalidDataException("The page15 Save As stream did not carry the Part One winner bit into Episode Two.");
        byte[] guardedAmuletData = amuletSession.Data.ToArray(), guardedAmulet = amuletSession.ItemRecords[amuletHandle].ToArray(); bool itemUseRefused = false;
        try { UseComponentItem(amuletSession, amuletHandle); } catch (NotSupportedException ex) when (ex.Message == "Resolve the Part One ending before continuing.") { itemUseRefused = true; }
        if (!itemUseRefused || !amuletSession.Data.SequenceEqual(guardedAmuletData) || !amuletSession.ItemRecords[amuletHandle].SequenceEqual(guardedAmulet))
            throw new InvalidDataException("Item use was not refused while the Part One ending save was pending.");
        foreach (var (kind, subtype) in new[] { ((byte)1, (ushort)4), ((byte)2, (ushort)8), ((byte)1, (ushort)5), ((byte)2, (ushort)7), ((byte)1, (ushort)8), ((byte)2, (ushort)9) })
            CheckDetectionSession(games[0], definitions, spells, kind, subtype);
        CheckMapScrollSession(games[0], definitions, spells, 18);
        CheckMapScrollSession(games[0], definitions, spells, 38);
        CheckShieldScrollSession(games[0], definitions, spells);
        CheckSpellLearningScrollSession(games[0], definitions, spells);
        CheckTrapDetectionWorld(games[0]);
        CheckEpisodeSpecificExpiryAdmission(games[0]);
        Console.WriteLine($"PASS explicit bag-component item use (not native menu ownership): {count} native traces cover Distillation of Water, Potion of Blindness (native type102 no-op), Heroism, Elixir of Speed, elemental resistance potions and scrolls, four resistance-mixture potions, Gain Level, healing, Shield, Phase Door and spell-learning scrolls, fear/attribute restoration, four single-attribute restore potions and eight attribute potions, Invisibility and True Sight, Levitation potion/scroll, mana restoration, Neutralize Poison potion/scroll, Detect Monsters potion/scroll, Detect Objects, Detect Traps potion/scroll, Map Quadrant/Map Level scrolls, the level-six story parchment and Hrungnir's amulet, including reveal, expiry, page state, spell-choice deferral, messages, timed-list cleanup, item retention/consumption, time, detection RNG and Phase Door relocation on native-save levels3–5.");
    }

    static void CheckRenderedItemContinuation(NeImage image, bool recoveryProducer = false)
    {
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(image, [45,45,45,45], animationTimeProvider: clock);
        const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", fields)!.GetValue(session)!;
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", fields)!.GetValue(session)!;
        var cached = OpeningSessionSelfTest.CreateCleanStartFloorSession(image, 0, [45,45,45,45], 0, 3);
        var cachedItems = (ItemStore)typeof(OpeningGameSession).GetField("items", fields)!.GetValue(cached)!;
        var cachedLevels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", fields)!.GetValue(cached)!;
        byte[] payload = LevelStorage.Encode(cached.Data, cachedLevels.World.MapObjects, index => cachedLevels.ObjectHandles[index], cachedItems.Record);
        cached.Data.Slice(0x3d86 + 3 * 36, 36).CopyTo(session.Data[(0x3d86 + 3 * 36)..]);
        ItemStore.Put(session.Data, 0x3d8c + 3 * 36, 0x4006);
        session.RestoreStepCachePayloads(new Dictionary<byte,byte[]> { [3] = payload }, new Dictionary<ushort,byte[]>(), 0x4008);
        uint random = 0;
        byte[] factory = ConsumableItemFactoryRules.Create(new(64,2,1,0), ItemDataRecovery.ReadBuilderSegment(image), StartingSpellRecovery.ReadTable(image), ref random);
        byte[] item = factory[..12].Concat(new byte[20]).ToArray(); item[10] = 0x22;
        ItemStore.Put(item,12,recoveryProducer ? (ushort)0x5069 : (ushort)0x5064); ItemStore.Put(item,14,4);
        ItemStore.Put(item,16,recoveryProducer ? (ushort)0 : (ushort)7); ItemStore.Put32(item,18,0);
        ItemStore.Put(item,22,0x1069); ItemStore.Put(item,26,10); // A real blocking producer, not an out-of-table no-op.
        ushort handle = items.Allocate(item);
        if (!items.InsertPlayer(7,handle)) throw new InvalidDataException("Animation hand setup failed.");
        ItemStore.Put(session.Data,0xb6,1);
        if (ItemStore.Read32(session.Data,0x3cfa)==0) ItemStore.Put32(session.Data,0x3cfa,1);
        if (!recoveryProducer && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
        {
            ItemStore.Put(session.Data, 0xb6, 0);
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "ordered-identify.sav"), session.EncodeApplicationSave());
            ItemStore.Put(session.Data, 0xb6, 1);
        }
        Action reset = levels.CaptureRollback();
        string before = JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
        var references = session.ItemRecords.ToDictionary(pair=>pair.Key,pair=>pair.Value);
        int emitted = 0; var previous = OriginalRandomRules.Trace;
        OriginalRandomRules.Trace = (_,_,_) => emitted++;
        try
        {
            var started = session.UseSelection(7);
            if (started.Casting is not { Phase:"animation", SpellIndex:0 } frame || ItemStore.Word(session.Data,0x4c28)!=handle ||
                ItemStore.Read32(item,18)!=unchecked(ItemStore.Read32(session.Data,0x3cfa)+36000) || !session.ItemRecords.ContainsKey(handle) || emitted!=0)
                throw new InvalidDataException("Rendered item did not retain native context/live cooldown/source before callback return.");
            string pending = JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            try { session.Move(1); throw new InvalidDataException("Movement interrupted item animation."); } catch(NotSupportedException) { }
            if (JsonSerializer.Serialize(TurnStepDriver.ExportState(session))!=pending || session.Snapshot().Casting!=frame || emitted!=0)
                throw new InvalidDataException("Unrelated input rolled back the pending item command.");
            clock.Advance(TimeSpan.FromMilliseconds(10));
            var second = session.AdvanceCast(frame.Id,frame.Sequence);
            string secondState = JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            _ = session.AdvanceCast(frame.Id,frame.Sequence);
            try { session.AdvanceCast(frame.Id,99); throw new InvalidDataException("Out-of-order animation frame was accepted."); } catch(ArgumentException) { }
            if (JsonSerializer.Serialize(TurnStepDriver.ExportState(session))!=secondState || emitted!=0)
                throw new InvalidDataException("Repeated/out-of-order frame changed item state or leaked RNG.");
            clock.Advance(TimeSpan.FromSeconds(1));
            var selected = session.AdvanceCast(second.Casting!.Id, second.Casting.Sequence);
            if (selected.Casting is not { Phase: "item-selection" } identify || ItemStore.Word(session.Data, 0x4c28) != handle || emitted != 0)
                throw new InvalidDataException("Rendered item did not continue into its original Identify selector.");
            var cancelled = session.SelectIdentifyItem(identify.Id, null);
            if (cancelled.Casting is not null || session.ItemRecords.ContainsKey(handle) || emitted != 600)
                throw new InvalidDataException("Cancelling Identify did not finish the preceding animation and item once.");
            reset(); emitted = 0;
            items.Resize(handle, 42); item = items.Record(handle); item[10] = 0x33;
            ItemStore.Put(item, 32, 0x1069); ItemStore.Put(item, 36, 1); // This SAME formerly unsupported105/1 input is preserved below as a positive.
            before = JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            references = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
            var failedStart = session.UseSelection(7); clock.Advance(TimeSpan.FromSeconds(1));
            var failedChoice = session.AdvanceCast(failedStart.Casting!.Id, failedStart.Casting.Sequence);
            // Preserve the SAME former105/1 negative as a completed detection producer.
            var detection=session.SelectIdentifyItem(failedChoice.Casting!.Id, handle);
            for(int i=0;detection.Casting is {Phase:"animation",SpellIndex:1} detecting&&i<12;i++)
                detection=session.AdvanceCast(detecting.Id,detecting.Sequence);
            if(detection.Casting is not null || session.ItemRecords.ContainsKey(handle) || emitted!=300)
                throw new InvalidDataException($"Original Identify→105/1 input did not complete ordered detection: phase={detection.Casting?.Phase}, item={session.ItemRecords.ContainsKey(handle)}, draws={emitted}.");
            reset();emitted=0;
            items.Resize(handle,42);item=items.Record(handle);item[10]=0x33;
            ItemStore.Put(item,32,0x1069);ItemStore.Put(item,36,4); // Preserve this former refusal as a recovered Phase Door composition.
            failedStart=session.UseSelection(7);clock.Advance(TimeSpan.FromSeconds(1));
            failedChoice=session.AdvanceCast(failedStart.Casting!.Id,failedStart.Casting.Sequence);
            var phase=session.SelectIdentifyItem(failedChoice.Casting!.Id,handle);
            for(int phaseFrame=0;phase.Casting is {Phase:"animation",SpellIndex:4} shifting&&phaseFrame<32;phaseFrame++)
                phase=session.AdvanceCast(shifting.Id,shifting.Sequence);
            if(phase.Casting is not null||session.ItemRecords.ContainsKey(handle)||emitted<=300)
                throw new InvalidDataException("Former Identify→Phase Door input did not complete relocation and ordered RNG.");
            reset();emitted=0;
            items.Resize(handle,42);item=items.Record(handle);item[10]=0x33;
            ItemStore.Put(item,32,0x1069);ItemStore.Put(item,36,25); // Preserve the former refusal as a completed Teleport continuation.
            failedStart=session.UseSelection(7);clock.Advance(TimeSpan.FromSeconds(1));
            failedChoice=session.AdvanceCast(failedStart.Casting!.Id,failedStart.Casting.Sequence);
            uint teleportClock=session.Snapshot().Clock;
            var teleport=session.SelectIdentifyItem(failedChoice.Casting!.Id,handle);
            bool sawTeleportArrival=false;
            for(int teleportFrame=0;teleport.Casting is {Phase:"animation",SpellIndex:25} shifting&&teleportFrame<32;teleportFrame++)
            {
                if(ItemStore.Word(session.Data,0x4c28)!=handle||!session.ItemRecords.ContainsKey(handle)||teleport.Clock!=teleportClock)
                    throw new InvalidDataException("Teleport released its current item or charged time before both phases completed.");
                sawTeleportArrival|=shifting.Appearing;
                teleport=session.AdvanceCast(shifting.Id,shifting.Sequence);
            }
            if(!sawTeleportArrival||teleport.Casting is not null||session.ItemRecords.ContainsKey(handle)||emitted<=300)
                throw new InvalidDataException("Former Identify→Teleport input did not complete relocation and ordered RNG.");
            reset();emitted=0;
            items.Resize(handle,42);item=items.Record(handle);item[10]=0x33;
            ItemStore.Put(item,32,0x108f);ItemStore.Put(item,36,0);
            failedStart=session.UseSelection(7);clock.Advance(TimeSpan.FromSeconds(1));
            failedChoice=session.AdvanceCast(failedStart.Casting!.Id,failedStart.Casting.Sequence);
            var slept=session.SelectIdentifyItem(failedChoice.Casting!.Id,handle);
            if(slept.Casting is not null||session.ItemRecords.ContainsKey(handle))
                throw new InvalidDataException("Former Identify-to-sleep input lost ordered completion.");
            reset();emitted=0;
            items.Resize(handle,42);item=items.Record(handle);item[10]=0x33;
            ItemStore.Put(item,32,0x1090);ItemStore.Put(item,36,0);
            failedStart=session.UseSelection(7);clock.Advance(TimeSpan.FromSeconds(1));
            failedChoice=session.AdvanceCast(failedStart.Casting!.Id,failedStart.Casting.Sequence);
            var noOp=session.SelectIdentifyItem(failedChoice.Casting!.Id,handle);
            if(noOp.Casting is not null||session.ItemRecords.ContainsKey(handle))
                throw new InvalidDataException("Native144 no-op lost ordered completion.");
            reset();emitted=0;
            items.Resize(handle,42);item=items.Record(handle);item[10]=0x33;
            ItemStore.Put(item,32,0x9069);ItemStore.Put(item,34,120);ItemStore.Put(item,36,0);
            failedStart=session.UseSelection(7);clock.Advance(TimeSpan.FromSeconds(1));
            failedChoice=session.AdvanceCast(failedStart.Casting!.Id,failedStart.Casting.Sequence);
            var delayedHealing=session.SelectIdentifyItem(failedChoice.Casting!.Id,handle);
            if(delayedHealing.Casting is not null||session.ItemRecords.ContainsKey(handle)||ItemStore.Word(session.Data,0x4e20)!=105||ItemStore.Word(session.Data,0x4e22)!=0)
                throw new InvalidDataException("Rendered Identify did not consume its source and queue delayed healing.");
            reset();emitted=0;
            items.Resize(handle,42);item=items.Record(handle);item[10]=0x33;
            ItemStore.Put(item,32,0x9069);ItemStore.Put(item,34,120);ItemStore.Put(item,36,32);
            failedStart=session.UseSelection(7);clock.Advance(TimeSpan.FromSeconds(1));
            failedChoice=session.AdvanceCast(failedStart.Casting!.Id,failedStart.Casting.Sequence);
            var delayedTraps=session.SelectIdentifyItem(failedChoice.Casting!.Id,handle);
            if(delayedTraps.Casting is not null||session.ItemRecords.ContainsKey(handle)||ItemStore.Word(session.Data,0x4e20)!=105||ItemStore.Word(session.Data,0x4e22)!=32)
                throw new InvalidDataException("Rendered Identify did not consume its source and queue delayed Create Traps.");
            reset();emitted=0;
            items.Resize(handle,42);item=items.Record(handle);item[10]=0x33;
            ItemStore.Put(item,32,0x9069);ItemStore.Put(item,34,120);ItemStore.Put(item,36,31);
            failedStart=session.UseSelection(7);clock.Advance(TimeSpan.FromSeconds(1));
            failedChoice=session.AdvanceCast(failedStart.Casting!.Id,failedStart.Casting.Sequence);
            var delayedTarget=session.SelectIdentifyItem(failedChoice.Casting!.Id,handle);
            if(delayedTarget.Casting is not null||session.ItemRecords.ContainsKey(handle)||ItemStore.Word(session.Data,0x4e20)!=105||ItemStore.Word(session.Data,0x4e22)!=31)
                throw new InvalidDataException("Rendered Identify did not consume its source and queue the delayed target.");
            reset();emitted=0;
            items.Resize(handle,42);item=items.Record(handle);item[10]=0x33;
            ItemStore.Put(item,32,0x9069);ItemStore.Put(item,34,120);ItemStore.Put(item,36,36);
            before=JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            references=session.ItemRecords.ToDictionary(pair=>pair.Key,pair=>pair.Value);
            failedStart=session.UseSelection(7);clock.Advance(TimeSpan.FromSeconds(1));
            failedChoice=session.AdvanceCast(failedStart.Casting!.Id,failedStart.Casting.Sequence);
            try { session.SelectIdentifyItem(failedChoice.Casting!.Id, handle); throw new InvalidDataException("Late unrecovered producer was accepted."); }
            catch (NotSupportedException error) when (error.Message.Contains("1080:0332", StringComparison.Ordinal)) { }
            if (JsonSerializer.Serialize(TurnStepDriver.ExportState(session)) != before || session.Snapshot().Casting is not null || emitted != 0 ||
                references.Any(pair => !ReferenceEquals(pair.Value, session.ItemRecords[pair.Key])))
                throw new InvalidDataException("Late Identify continuation refusal did not restore command-start state, arrays and RNG.");
            item[10] = 0x22;
            Action restore = levels.CaptureRollback();
            ((List<(ushort Count,ushort Page)>)levels.PendingStoryPages).Add((1,12)); restore();
            if (levels.PendingStoryPages.Count!=0) throw new InvalidDataException("World rollback retained newly queued story pages.");
            items.Resize(handle, 32); item = items.Record(handle);
            ItemStore.Put(item,22,0x1064); ItemStore.Put(item,26,7); ItemStore.Put(item,28,3);
            var first = session.UseSelection(7);
            clock.Advance(TimeSpan.FromSeconds(1));
            var next = session.AdvanceCast(first.Casting!.Id,first.Casting.Sequence);
            if(next.Casting is not {Phase:"animation"} || next.Casting.Id==first.Casting.Id || emitted!=0)
                throw new InvalidDataException("Second native animation did not suspend its own callback.");
            string nextState=JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            _=session.AdvanceCast(first.Casting.Id,first.Casting.Sequence);
            if(JsonSerializer.Serialize(TurnStepDriver.ExportState(session))!=nextState||emitted!=0)
                throw new InvalidDataException("Retried completed frame changed the next descriptor animation.");
            clock.Advance(TimeSpan.FromSeconds(1));
            var finished=session.AdvanceCast(next.Casting.Id,next.Casting.Sequence);
            if(finished.Casting is not null||session.ItemRecords.ContainsKey(handle)||ItemStore.Word(session.Data,0x4c28)!=0||emitted!=600||
                finished.Message.Split("You feel healthier!",StringSplitOptions.None).Length!=3)
                throw new InvalidDataException("Rendered descriptor continuation did not finalize once with ordered notices/RNG.");
        }
        finally { OriginalRandomRules.Trace=previous; }
    }

    static void CheckOrderedRemoveCurse(NeImage image)
    {
        foreach (var (cancel, empty) in new[] { (false, false), (true, false), (true, true) })
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new CachedEntryClock());
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
            uint random = 0;
            byte[] factory = EffectItemFactoryRules.Create(new(6, 10, 5, 8), ItemDataRecovery.ReadBuilderSegment(image), ref random);
            byte[] item = factory[..12].Concat(new byte[20]).ToArray(); item[8] = 4; item[9] = empty ? (byte)7 : (byte)5; item[10] = 0x22;
            ItemStore.Put(item, 12, 0x1069); ItemStore.Put(item, 16, 17);
            ItemStore.Put(item, 22, 0x1064); ItemStore.Put(item, 26, 20); ItemStore.Put(item, 28, 8);
            ushort handle = items.Allocate(item);
            if (!items.InsertPlayer(7, handle)) throw new InvalidDataException("Remove Curse source hand setup failed.");
            ItemStore.Put(session.Data, 0xb6, 0); ItemStore.Put(session.Data, 0x4cfc, 1);
            if (!cancel && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "ordered-remove-curse.sav"), session.EncodeApplicationSave());
            uint before = session.Snapshot().Clock;
            byte[] descriptors = item[10..].ToArray(), knowledge = session.Data.Slice(0x3d6c, 32).ToArray();
            var pending = session.UseSelection(7);
            if (pending.Casting is not { Phase: "item-selection", SpellIndex: 17 } selection || pending.Clock != before ||
                ItemStore.Word(session.Data, 0x3d66) != 25 || ItemStore.Word(session.Data, 0x4c28) != handle ||
                pending.RemoveCurseTargets?.Length != (empty ? 0 : 1))
                throw new InvalidDataException("Item Remove Curse did not expose its native selector independently of learned spells.");
            string state = JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            foreach (Action invalid in new Action[]
            {
                () => session.SelectIdentifyItem(selection.Id, handle),
                () => session.SelectRemoveCurseItem(Guid.NewGuid(), handle),
                () => session.SelectRemoveCurseItem(selection.Id, ushort.MaxValue)
            })
            {
                try { invalid(); throw new InvalidDataException("Invalid Remove Curse selection was accepted."); } catch (ArgumentException) { }
                if (JsonSerializer.Serialize(TurnStepDriver.ExportState(session)) != state)
                    throw new InvalidDataException("Invalid Remove Curse selection changed the pending command.");
            }
            try { session.Move(1); throw new InvalidDataException("Movement interrupted Remove Curse."); } catch (NotSupportedException) { }
            try { session.EncodeApplicationSave(); throw new InvalidDataException("Pending Remove Curse allowed saving."); } catch (NotSupportedException) { }
            if (JsonSerializer.Serialize(TurnStepDriver.ExportState(session)) != state)
                throw new InvalidDataException("Blocked input changed pending Remove Curse state.");
            var completed = session.SelectRemoveCurseItem(selection.Id, cancel ? null : handle);
            if (completed.Casting is not null || completed.Clock - before != 50 || ItemStore.Word(session.Data, 0x3d66) != 0 ||
                ItemStore.Word(session.Data, 0x4c28) != 0 || item[9] != (cancel && !empty ? 5 : 7) ||
                !descriptors.AsSpan().SequenceEqual(item.AsSpan(10)) || !knowledge.AsSpan().SequenceEqual(session.Data.Slice(0x3d6c, 32)) ||
                completed.Message != "You feel healthier!")
                throw new InvalidDataException("Remove Curse changed knowledge/descriptors, added a notice, or duplicated its caller tail.");
            var reloaded = OpeningGameSession.RestoreApplicationSave(image, session.EncodeApplicationSave()).Snapshot();
            if (reloaded.Clock != completed.Clock || reloaded.Equipment.Single(slot => slot.Slot == 7).Name != completed.Equipment.Single(slot => slot.Slot == 7).Name)
                throw new InvalidDataException("Completed Remove Curse source did not survive save/reload.");
        }
    }

    sealed class CachedEntryClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    static void CheckIdentifyVariant(OpeningGameSession session, ushort handle)
    {
        if (!session.SnapshotBagComposition().Bag.Single(item => item.Handle == handle).CanUse)
            throw new InvalidDataException("A valid Identify property variant was not offered for use.");
        uint before = session.Snapshot().Clock;
        bool consumed = (session.ItemRecords[handle][8] & 0x10) != 0;
        var pending = UseComponentItem(session, handle);
        if (pending.Casting is not { Phase: "item-selection" } selection || pending.Clock != before ||
            ItemStore.Word(session.Data, 0x3d66) != 15 || ItemStore.Word(session.Data, 0x4c28) != handle)
            throw new InvalidDataException("Identify variant did not retain its source and native modal context.");
        string state = JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
        try { session.SelectIdentifyItem(selection.Id, ushort.MaxValue); throw new InvalidDataException("Invalid Identify target was admitted."); }
        catch (ArgumentException) { }
        try { session.EncodeApplicationSave(); throw new InvalidDataException("Pending Identify allowed saving."); }
        catch (NotSupportedException) { }
        if (JsonSerializer.Serialize(TurnStepDriver.ExportState(session)) != state)
            throw new InvalidDataException("Invalid Identify input changed the pending command.");
        var completed = session.SelectIdentifyItem(selection.Id, null);
        if (completed.Casting is not null || ItemStore.Word(session.Data, 0x3d66) != 0 || ItemStore.Word(session.Data, 0x4c28) != 0 ||
            session.ItemRecords.ContainsKey(handle) == consumed || completed.Clock - before != ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)))
            throw new InvalidDataException("Identify cancel did not complete consumption and one caller time charge.");
    }

    static OpeningSnapshot UseComponentItem(OpeningGameSession session, ushort handle)
    {
        var result = session.UseBagComposition(handle);
        for (int frame = 0; result.Casting is { Phase: "animation", SpellIndex: 0 or 4 or 25 } pending && frame < 512; frame++)
            result = session.AdvanceCast(pending.Id, pending.Sequence);
        if (result.Casting is { Phase: "animation", SpellIndex: 0 or 4 or 25 })
            throw new InvalidDataException("Component animation clock did not reach the native one-second deadline.");
        return result;
    }

    sealed class AdvancingAnimationClock : TimeProvider
    {
        DateTimeOffset now = new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() { var result = now; now += TimeSpan.FromSeconds(1); return result; }
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    static Func<int> OneBatchClock()
    {
        int value = -100;
        return () => value += 100;
    }

    static void CheckAnimationRandom()
    {
        var bounds = new List<ushort>(300);
        OriginalRandomRules.Trace = (_, bound, _) => bounds.Add(bound);
        uint actual;
        try { actual = HealingItemAnimationRules.AdvanceRandom(0x12345678, OneBatchClock()); }
        finally { OriginalRandomRules.Trace = null; }
        uint expected = 0x12345678;
        for (int particle = 0; particle < 100; particle++)
            foreach (ushort bound in new ushort[] { 32, 32, 8 }) expected = OriginalRandomRules.Next(expected, bound).State;
        if (actual != expected || bounds.Count != 300 || bounds.Where((bound, index) => bound != new ushort[] { 32, 32, 8 }[index % 3]).Any())
            throw new InvalidDataException("Native healing animation must consume 100 ordered (32,32,8) random triplets.");

        int[] samples = [1000, 999, 1100]; int sampleIndex = 0;
        actual = HealingItemAnimationRules.AdvanceRandom(0x12345678, () => samples[sampleIndex++]);
        uint twoBatches = expected;
        for (int draw = 0; draw < 300; draw++) twoBatches = OriginalRandomRules.Next(twoBatches, new ushort[] { 32, 32, 8 }[draw % 3]).State;
        if (actual != twoBatches || sampleIndex != samples.Length)
            throw new InvalidDataException("Native healing animation must draw another batch until its DOS clock reaches the one-second deadline.");

        int clockReads = 0;
        int[] midnight = [8_639_950, 0, 50];
        actual = HealingItemAnimationRules.AdvanceRandom(0x12345678, () => midnight[clockReads++]);
        if (actual != twoBatches || clockReads != 3)
            throw new InvalidDataException("Native healing animation clock rollover differs from DOS centisecond behavior.");
    }

    static void CheckVisibleHealingAnimationSession(NeImage image)
    {
        var clock = new AdvancingAnimationClock();
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: clock);
        ItemStore.Put(session.Data, 0xb6, 1); ItemStore.Put(session.Data, 0x4cfc, 1);
        uint initialRandom = 0x12345678; ItemStore.Put32(session.Data, 0x4eb2, initialRandom);
        uint factoryRandom = 0;
        byte[] potion = ConsumableItemFactoryRules.Create(new(64, 2, 1, 0),
            ItemDataRecovery.ReadBuilderSegment(image), StartingSpellRecovery.ReadTable(image), ref factoryRandom);
        ushort handle = AttachItem(session, image, potion);
        var bounds = new List<ushort>(300); var previousTrace = OriginalRandomRules.Trace;
        OpeningSnapshot used;
        try
        {
            OriginalRandomRules.Trace = (_, bound, _) => bounds.Add(bound);
            used = UseComponentItem(session, handle);
        }
        finally { OriginalRandomRules.Trace = previousTrace; }
        uint expected = HealingItemAnimationRules.AdvanceRandom(initialRandom, OneBatchClock());
        if (factoryRandom != 0 || used.Health <= 1 || used.Bag.Any(item => item.Handle == handle) ||
            ItemStore.Read32(session.Data, 0x4eb2) != expected || bounds.Count != 300 ||
            bounds.Where((bound, index) => bound != new ushort[] { 32, 32, 8 }[index % 3]).Any())
            throw new InvalidDataException("Visible healing-item use did not consume the native 100-particle RNG batch before applying and consuming the potion.");
    }

    static void CheckEpisodeSpecificExpiryAdmission(NeImage image)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var items = new ItemStore(world, image);
        byte[] data = world.Player.Data;
        ItemStore.Put(data, 0x4e1e, 1); ItemStore.Put(data, 0x4e20, 40); ItemStore.Put(data, 0x4e22, 0xffff);
        bool episodeOneRefused = false;
        try { PlayerExpiryQueue.RequireSupported(data, items); }
        catch (NotSupportedException) { episodeOneRefused = true; }
        ItemStore.Put(data, 0x4e1e, 0); ItemStore.Put(data, 0x4e20, 0); ItemStore.Put(data, 0x4e22, 0);
        ItemStore.Put(data, 0x4f1e, 1); ItemStore.Put(data, 0x4f20, 40); ItemStore.Put(data, 0x4f22, 0xffff);
        PlayerExpiryQueue.RequireSupportedEpisodeTwo(data, items);
        PlayerExpiryQueue.RequireSupportedEpisodeTwoEffect(new(1, 40, 0xffff, 0, 0));
        if (!episodeOneRefused) throw new InvalidDataException("C1 admitted a C2-only timed resistance callback.");

        ItemStore.Put(data, 0x4e1e, 1); ItemStore.Put(data, 0x4e20, 103);
        ItemStore.Put(data, 0x4d04, 1); ItemStore.Put32(data, 0x4d06, 0);
        for (int spell = 0; spell < 32; spell++) data[0x63e + spell * 12] = 255;
        byte[] before = data.ToArray(); int recordCount = items.Records.Count;
        foreach (Action advance in new Action[] { () => PlayerExpiryQueue.RequireSupported(data, items), () => PlayerExpiryQueue.Advance(data, items, image, 1) })
        {
            bool refused = false;
            try { advance(); } catch (NotSupportedException error) { refused = error.Message.Contains("owning player-expiry continuation", StringComparison.Ordinal); }
            if (!refused || !data.SequenceEqual(before) || items.Records.Count != recordCount)
                throw new InvalidDataException("Unowned player-expiry spell choice did not refuse before changing data, RNG or allocations.");
        }

    }

    static void CheckAttributeRestoreFixture(NeImage image, JsonElement trace)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        Convert.FromHexString(trace.GetProperty("attributesBeforeHex").GetString()!).CopyTo(data, 0x4ce8);
        ItemStore.Put32(items.Record(items.PlayerHandle), 20, trace.GetProperty("playerCapacityBefore").GetUInt32());
        var messages = new List<string>();
        for (int attribute = 0; attribute < 4; attribute++)
        {
            int modifier = unchecked((sbyte)data[0x4cf4 + attribute]);
            if (modifier < 0) messages.AddRange(PlayerAttributeEffects.Apply(data, image, attribute, (short)-modifier, flags: 2, items: items));
        }
        byte[] expected = Convert.FromHexString(trace.GetProperty("attributesAfterHex").GetString()!);
        if (!data.AsSpan(0x4ce8, expected.Length).SequenceEqual(expected) ||
            ItemStore.Read32(items.Record(items.PlayerHandle), 20) != trace.GetProperty("playerCapacityAfter").GetUInt32() ||
            !messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("text").GetString()!)) ||
            trace.GetProperty("messages").EnumerateArray().Any(message => message.GetProperty("mode").GetInt32() != 1))
            throw new InvalidDataException("Potion of Restore Attributes differs from native component, derived-stat, capacity or message state.");
    }

    static void CheckAttributePotionFixture(NeImage image, JsonElement trace)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        Convert.FromHexString(trace.GetProperty("attributesBeforeHex").GetString()!).CopyTo(data, 0x4ce8);
        ItemStore.Put32(items.Record(items.PlayerHandle), 20, trace.GetProperty("playerCapacityBefore").GetUInt32());
        int attribute = trace.GetProperty("attributeIndex").GetInt32(); short delta = trace.GetProperty("attributeDelta").GetInt16();
        ushort flags = trace.GetProperty("attributeFlags").GetUInt16();
        string[] messages = PlayerAttributeEffects.Apply(data, image, attribute, delta, flags, items);
        byte[] expected = Convert.FromHexString(trace.GetProperty("attributesAfterHex").GetString()!);
        if (!data.AsSpan(0x4ce8, expected.Length).SequenceEqual(expected) ||
            ItemStore.Read32(items.Record(items.PlayerHandle), 20) != trace.GetProperty("playerCapacityAfter").GetUInt32() ||
            !messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("text").GetString()!)) ||
            trace.GetProperty("messages").EnumerateArray().Any(message => message.GetProperty("mode").GetInt32() != 1))
            throw new InvalidDataException("Attribute potion differs from native component, derived-stat, capacity or message state.");
    }

    static void CheckSingleAttributeRestoreFixture(NeImage image, JsonElement trace)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        Convert.FromHexString(trace.GetProperty("attributesBeforeHex").GetString()!).CopyTo(data, 0x4ce8);
        ItemStore.Put32(items.Record(items.PlayerHandle), 20, trace.GetProperty("playerCapacityBefore").GetUInt32());
        int attribute = trace.GetProperty("restoredAttribute").GetInt32(); var messages = new List<string>(2);
        int modifier4 = unchecked((sbyte)data[0x4cf0 + attribute]);
        if (modifier4 < 0) messages.AddRange(PlayerAttributeEffects.Apply(data, image, attribute, unchecked((short)-modifier4), flags: 4, items));
        int modifier2 = unchecked((sbyte)data[0x4cf4 + attribute]);
        if (modifier2 < 0) messages.AddRange(PlayerAttributeEffects.Apply(data, image, attribute, unchecked((short)-modifier2), flags: 2, items));
        byte[] expected = Convert.FromHexString(trace.GetProperty("attributesAfterHex").GetString()!);
        JsonElement[] nativeMessages = trace.GetProperty("messages").EnumerateArray().ToArray();
        if (!data.AsSpan(0x4ce8, expected.Length).SequenceEqual(expected) ||
            ItemStore.Read32(items.Record(items.PlayerHandle), 20) != trace.GetProperty("playerCapacityAfter").GetUInt32() ||
            !messages.SequenceEqual(nativeMessages.Select(message => message.GetProperty("text").GetString()!)) ||
            nativeMessages.Any(message => message.GetProperty("mode").GetInt32() != 1))
            throw new InvalidDataException("Single-attribute restoration differs from native component, derived-stat, capacity or message state.");
    }

    static string AttributePotionMessage(NeImage image, int attribute, int delta)
    {
        byte[] code = image.Data(image.Segments[16]);
        ushort text = ItemStore.Word(code, (delta < 0 ? 0x1453 : 0x145b) + (attribute + 4) * 2);
        return OriginalTextRecovery.Read(image, 0x69).Replace("%i", OriginalTextRecovery.Read(image, text), StringComparison.Ordinal);
    }

    static string CheckElementalResistanceFixture(NeImage image, JsonElement trace, ushort effect)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        JsonElement[] before = trace.GetProperty("resistanceValuesBefore").EnumerateArray().ToArray();
        for (int index = 0; index < before.Length; index++) ItemStore.Put(data, 0x4918 + index * 2, before[index].GetUInt16());
        var levels = new LevelWorld(world, items, image);
        string applied = trace.GetProperty("kind").GetByte() == 2 ? levels.ApplyResistanceScroll(effect) : levels.ApplyResistancePotion(effect);
        JsonElement[] afterUse = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
        JsonElement[] messages = trace.GetProperty("messages").EnumerateArray().ToArray(); JsonElement expiry = trace.GetProperty("resistanceExpiry");
        int expectedMessageMode = trace.GetProperty("kind").GetByte() == 2 ? 0 : 1;
        bool appliedMatches = applied == messages[0].GetProperty("text").GetString() && messages.Length == 1 && messages[0].GetProperty("mode").GetInt32() == expectedMessageMode &&
            afterUse.Select((value, index) => ItemStore.Word(data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentBefore").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleBefore").GetUInt16();
        string[] expiryMessages = PlayerExpiryQueue.Advance(data, items, image, 30);
        JsonElement[] expectedExpiryValues = expiry.GetProperty("valuesAfter").EnumerateArray().ToArray();
        JsonElement[] nativeExpiryMessages = expiry.GetProperty("messages").EnumerateArray().ToArray();
        bool expiryMatches = expiryMessages.SequenceEqual(nativeExpiryMessages.Select(message => message.GetProperty("text").GetString()!)) &&
            nativeExpiryMessages.Length == 1 && nativeExpiryMessages[0].GetProperty("mode").GetInt32() == 1 &&
            expectedExpiryValues.Select((value, index) => ItemStore.Word(data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentAfter").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleAfter").GetUInt16();
        if (!appliedMatches || !expiryMatches)
            throw new InvalidDataException($"Elemental resistance item type{effect} or its expiry differs from native: applied={appliedMatches}, expiry={expiryMatches}.");
        return applied;
    }

    static string[] ResistanceMixtureMessages(NeImage image, JsonElement trace, ushort strongerType, ushort weakerType)
    {
        short[] values = trace.GetProperty("resistanceValuesBefore").EnumerateArray().Select(value => unchecked((short)value.GetUInt16())).ToArray();
        ushort[] messages = CombatDataRecovery.ReadResistanceMessages(image); List<string> result = [];
        foreach (var (type, delta) in new[] { (strongerType, (short)2), (weakerType, (short)-1) })
        {
            int index = type - 35; var change = ResistanceEffectRules.Change((ushort)index, values[index], delta, 1, messages);
            values[index] = change.Value; result.Add(PlayerExpiryQueue.FormatNotice(image, change.Notice));
        }
        return result.ToArray();
    }

    static void CheckResistanceMixtureFixture(NeImage image, JsonElement trace, ushort strongerType, ushort weakerType)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        JsonElement[] before = trace.GetProperty("resistanceValuesBefore").EnumerateArray().ToArray();
        for (int index = 0; index < before.Length; index++) ItemStore.Put(data, 0x4918 + index * 2, before[index].GetUInt16());
        var levels = new LevelWorld(world, items, image); string applied = levels.ApplyResistanceMixture(strongerType, weakerType);
        JsonElement[] afterUse = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
        JsonElement[] messages = trace.GetProperty("messages").EnumerateArray().ToArray(); JsonElement expiry = trace.GetProperty("resistanceMixtureExpiry");
        ushort queue = ItemStore.Word(data, 0x4ce6);
        string currentBeforeExpiry = Convert.ToHexString(data.AsSpan(0x4e1e, 10));
        string queueBeforeExpiry = queue == 0 ? "null" : Convert.ToHexString(items.Record(queue));
        string expectedQueueBeforeExpiry = expiry.GetProperty("queueBeforeHex").GetString()!;
        string actualResistance = string.Join(",", Enumerable.Range(0, 22).Select(index => ItemStore.Word(data, 0x4918 + index * 2)));
        string expectedResistance = string.Join(",", afterUse.Select(value => value.GetUInt16()));
        bool appliedMatches = messages.Length == 2 && messages.All(message => message.GetProperty("mode").GetInt32() == 1) &&
            applied == string.Join("\r\n", messages.Select(message => message.GetProperty("text").GetString())) &&
            afterUse.Select((value, index) => ItemStore.Word(data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            currentBeforeExpiry.Equals(expiry.GetProperty("currentBefore").GetString()!, StringComparison.OrdinalIgnoreCase) &&
            queue != 0 && queueBeforeExpiry.Equals(expectedQueueBeforeExpiry, StringComparison.OrdinalIgnoreCase);
        PlayerExpiryQueue.RequireSupported(data, items);
        string[] expiryMessages = PlayerExpiryQueue.Advance(data, items, image, 30);
        JsonElement[] expectedValues = expiry.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
        JsonElement[] nativeExpiryMessages = expiry.GetProperty("messages").EnumerateArray().ToArray();
        bool expiryMatches = expiryMessages.SequenceEqual(nativeExpiryMessages.Select(message => message.GetProperty("text").GetString()!)) &&
            nativeExpiryMessages.Length == 2 && nativeExpiryMessages.All(message => message.GetProperty("mode").GetInt32() == 1) &&
            expectedValues.Select((value, index) => ItemStore.Word(data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentAfter").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleAfter").GetUInt16();
        if (!appliedMatches || !expiryMatches)
            throw new InvalidDataException($"Resistance mixture subtype{trace.GetProperty("subtype").GetUInt16()} use or expiry differs from native: applied={appliedMatches}, text='{applied}', expected='{string.Join("|", messages.Select(message => message.GetProperty("text").GetString()))}', resistance={actualResistance}/{expectedResistance}, current={currentBeforeExpiry}/{expiry.GetProperty("currentBefore").GetString()}, queue={queue}/{expiry.GetProperty("queueHandleBefore").GetUInt16()}:{queueBeforeExpiry}/{expectedQueueBeforeExpiry}, expiry={expiryMatches}.");
    }

    static void CheckInvisibilityPotionFixture(NeImage image, JsonElement trace)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        JsonElement[] before = trace.GetProperty("resistanceValuesBefore").EnumerateArray().ToArray();
        for (int index = 0; index < before.Length; index++) ItemStore.Put(data, 0x4918 + index * 2, before[index].GetUInt16());
        var levels = new LevelWorld(world, items, image); levels.ApplyInvisibilityPotion();
        JsonElement[] afterUse = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray(); JsonElement expiry = trace.GetProperty("invisibilityExpiry");
        bool appliedMatches = afterUse.Select((value, index) => ItemStore.Word(data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentBefore").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleBefore").GetUInt16();
        string[] messages = PlayerExpiryQueue.Advance(data, items, image, 30);
        JsonElement[] expiredValues = expiry.GetProperty("valuesAfter").EnumerateArray().ToArray(); JsonElement[] expectedMessages = expiry.GetProperty("messages").EnumerateArray().ToArray();
        bool expiryMatches = messages.SequenceEqual(expectedMessages.Select(message => message.GetProperty("text").GetString()!)) && expectedMessages.Length == 0 &&
            expiredValues.Select((value, index) => ItemStore.Word(data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentAfter").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleAfter").GetUInt16();
        if (!appliedMatches || !expiryMatches) throw new InvalidDataException($"Invisibility potion type71 or its expiry differs from native: applied={appliedMatches}, expiry={expiryMatches}.");
    }

    static void CheckTrueSightPotionFixture(NeImage image, JsonElement trace)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        JsonElement[] before = trace.GetProperty("resistanceValuesBefore").EnumerateArray().ToArray();
        for (int index = 0; index < before.Length; index++) ItemStore.Put(data, 0x4918 + index * 2, before[index].GetUInt16());
        var levels = new LevelWorld(world, items, image); levels.ApplyTrueSightPotion();
        JsonElement[] afterUse = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray(); JsonElement expiry = trace.GetProperty("trueSightExpiry");
        bool appliedMatches = afterUse.Length == 22 && afterUse.Select((value, index) => ItemStore.Word(data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentBefore").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleBefore").GetUInt16();
        string[] messages = PlayerExpiryQueue.Advance(data, items, image, 30);
        JsonElement[] expiredValues = expiry.GetProperty("valuesAfter").EnumerateArray().ToArray(); JsonElement[] expectedMessages = expiry.GetProperty("messages").EnumerateArray().ToArray();
        bool expiryMatches = messages.SequenceEqual(expectedMessages.Select(message => message.GetProperty("text").GetString()!)) && expectedMessages.Length == 0 &&
            expiredValues.Length == 22 && expiredValues.Select((value, index) => ItemStore.Word(data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentAfter").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleAfter").GetUInt16();
        if (!appliedMatches || !expiryMatches) throw new InvalidDataException($"True Sight potion type73 or its expiry differs from native: applied={appliedMatches}, expiry={expiryMatches}.");
    }

    static void CheckType102PotionFixture(NeImage image, JsonElement trace)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        JsonElement expiry = trace.GetProperty("type102Expiry"); PlayerExpiryQueue.InsertType102(data, items, 30);
        PlayerExpiryQueue.RequireSupported(data, items);
        byte[] before = data.ToArray(); bool installed = data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentBefore").GetString()!));
        string[] messages = PlayerExpiryQueue.Advance(data, items, image, 30);
        bool onlyTimerChanged = Enumerable.Range(0, data.Length).All(offset => offset is 0x4e1e or 0x4e1f || data[offset] == before[offset]);
        bool expired = data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentAfter").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleAfter").GetUInt16() && messages.Length == 0;
        if (!installed || !onlyTimerChanged || !expired)
            throw new InvalidDataException($"Type-102 potion timer differs from native: installed={installed}, onlyTimerChanged={onlyTimerChanged}, expired={expired}.");
    }

    static void CheckHeroismPotionFixture(NeImage image, JsonElement trace)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        JsonElement[] before = trace.GetProperty("resistanceValuesBefore").EnumerateArray().ToArray();
        for (int index = 0; index < before.Length; index++) ItemStore.Put(data, 0x4918 + index * 2, before[index].GetUInt16());
        var levels = new LevelWorld(world, items, image); levels.ApplyHeroismPotion();
        JsonElement[] afterUse = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray(); JsonElement expiry = trace.GetProperty("heroismExpiry");
        bool appliedMatches = afterUse.Length == 22 && afterUse.Select((value, index) => ItemStore.Word(data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentBefore").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleBefore").GetUInt16();
        PlayerExpiryQueue.RequireSupported(data, items);
        string[] messages = PlayerExpiryQueue.Advance(data, items, image, 30);
        bool expiryMatches = messages.Length == 0 && expiry.GetProperty("messages").GetArrayLength() == 0 &&
            ItemStore.Word(data, 0x4938) == expiry.GetProperty("valueAfter").GetUInt16() &&
            before.Select((value, index) => ItemStore.Word(data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentAfter").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleAfter").GetUInt16();
        if (!appliedMatches || !expiryMatches)
            throw new InvalidDataException($"Heroism type61 use or expiry differs from native for initial value {trace.GetProperty("heroismInitial").GetInt32()}: applied={appliedMatches}, expiry={expiryMatches}.");
    }

    static void CheckSpeedPotionFixture(NeImage image, JsonElement trace)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        ItemStore.Put(data, 0x4d14, unchecked((ushort)trace.GetProperty("speedInitial").GetInt32()));
        var levels = new LevelWorld(world, items, image); string used = levels.ApplySpeedPotion();
        JsonElement expiry = trace.GetProperty("speedExpiry"); JsonElement useMessage = trace.GetProperty("messages")[0];
        bool appliedMatches = used == useMessage.GetProperty("text").GetString() && useMessage.GetProperty("mode").GetInt32() == 1 &&
            ItemStore.Word(data, 0x4d14) == expiry.GetProperty("divisorBefore").GetUInt16() &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentBefore").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleBefore").GetUInt16();
        PlayerExpiryQueue.RequireSupported(data, items);
        string[] messages = PlayerExpiryQueue.Advance(data, items, image, 30);
        JsonElement[] expectedMessages = expiry.GetProperty("messages").EnumerateArray().ToArray();
        bool expiryMatches = expectedMessages.Length == 1 && expectedMessages[0].GetProperty("mode").GetInt32() == 1 &&
            messages.SequenceEqual(expectedMessages.Select(message => message.GetProperty("text").GetString()!)) &&
            ItemStore.Word(data, 0x4d14) == expiry.GetProperty("divisorAfter").GetUInt16() &&
            data.AsSpan(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentAfter").GetString()!)) &&
            ItemStore.Word(data, 0x4ce6) == expiry.GetProperty("queueHandleAfter").GetUInt16() &&
            messages[0] == OriginalTextRecovery.Read(image, 0x2b9);
        if (!appliedMatches || !expiryMatches)
            throw new InvalidDataException($"Elixir of Speed type60 use or expiry differs from native: applied={appliedMatches} text='{used}' timer={Convert.ToHexString(data.AsSpan(0x4e1e, 10))}/{expiry.GetProperty("currentBefore").GetString()} divisor={ItemStore.Word(data, 0x4d14)}/{expiry.GetProperty("divisorBefore").GetUInt16()} queue={ItemStore.Word(data, 0x4ce6)}/{expiry.GetProperty("queueHandleBefore").GetUInt16()}; expiry={expiryMatches} messages={string.Join("|", messages)} divisor={ItemStore.Word(data, 0x4d14)}/{expiry.GetProperty("divisorAfter").GetUInt16()} timer={Convert.ToHexString(data.AsSpan(0x4e1e, 10))}/{expiry.GetProperty("currentAfter").GetString()} queue={ItemStore.Word(data, 0x4ce6)}/{expiry.GetProperty("queueHandleAfter").GetUInt16()}.");
    }

    static void CheckElementalResistanceSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        foreach (var (kind, subtype) in new[] { ((byte)1, (ushort)18), ((byte)2, (ushort)25) })
        {
            JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == kind &&
                candidate.GetProperty("subtype").GetUInt16() == subtype && candidate.GetProperty("resistanceInitial").GetInt32() == 0);
            var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint random = trace.GetProperty("factoryRandomBefore").GetUInt32();
            byte[] item = ConsumableItemFactoryRules.Create(new(64, subtype, kind, 0), definitions, spells, ref random);
            if (!item.SequenceEqual(Convert.FromHexString(trace.GetProperty("itemHex").GetString()!)) || random != trace.GetProperty("factoryRandomAfter").GetUInt32())
                throw new InvalidDataException($"Elemental resistance kind{kind} subtype{subtype} factory record differs from native.");
            ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
            int knowledgeOffset = (kind == 1 ? 0x3d6c : 0x3d7c) + (subtype >> 3); byte knowledge = session.Data[knowledgeOffset]; uint worldRandom = ItemStore.Read32(session.Data, 0x4eb2);
            // The old component capture has no particle RNG. The phase1 visible
            // producer now uses the independently native-compared2470 batch rule;
            // whole ordered-use animation/RNG is checked by the native driver.
            uint expectedRandom = kind == 2 && ItemStore.Word(session.Data,0xb6)!=0 && session.Data[0x4eb6]==1
                ? HealingItemAnimationRules.AdvanceRandom(worldRandom, OneBatchClock()) : worldRandom;
            var used = UseComponentItem(session, handle); JsonElement[] values = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
            bool stateMatches = values.Select((value, index) => ItemStore.Word(session.Data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
                session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(trace.GetProperty("resistanceExpiry").GetProperty("currentBefore").GetString()!));
            bool sessionMatches = before.Bag.Single(entry => entry.Handle == handle).CanUse && stateMatches &&
                used.Message == trace.GetProperty("messages")[0].GetProperty("text").GetString() &&
                session.Data[knowledgeOffset] == (byte)(knowledge | (1 << (subtype & 7))) &&
                !used.Bag.Any(entry => entry.Handle == handle) && !session.ItemRecords.ContainsKey(handle) &&
                used.Clock - before.Clock == unchecked(trace.GetProperty("clockAfter").GetUInt32() - trace.GetProperty("clockBefore").GetUInt32()) &&
                ItemStore.Read32(session.Data, 0x4eb2) == expectedRandom && used.Bag.Any(entry => entry.Handle == duplicate);
            if (!sessionMatches) throw new InvalidDataException($"Opening session elemental resistance kind{kind} subtype{subtype} differs from native state, message, identification, time or consumption.");

            var guarded = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); byte[] malformed = item.ToArray(); malformed[16]++;
            if (ResistancePotionRules.TryRead(malformed, out _)) throw new InvalidDataException($"Modified elemental resistance kind{kind} subtype{subtype} record was admitted.");
            CheckSupportedPropertyVariant(image, malformed);
        }
    }

    static void CheckPhaseDoorScrollSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 2 &&
            candidate.GetProperty("subtype").GetUInt16() == 6 && candidate.GetProperty("knowledgeByte").ValueKind == JsonValueKind.Null &&
            (!candidate.TryGetProperty("itemValueOverride", out var value) || value.ValueKind == JsonValueKind.Null));
        uint factoryRandom = trace.GetProperty("factoryRandomBefore").GetUInt32();
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 6, 2, 0), definitions, spells, ref factoryRandom);
        JsonElement phaseDoor = trace.GetProperty("phaseDoor");
        byte[] nativeBefore = Convert.FromHexString(phaseDoor.GetProperty("before").GetProperty("data").GetString()!);
        byte[] nativeAfter = Convert.FromHexString(phaseDoor.GetProperty("after").GetProperty("data").GetString()!);
        if (!item.SequenceEqual(Convert.FromHexString(trace.GetProperty("itemHex").GetString()!)) ||
            factoryRandom != trace.GetProperty("factoryRandomAfter").GetUInt32())
            throw new InvalidDataException("Phase Door scroll factory record differs from the native use trace.");
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), 0x12345678);

        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: trace.GetProperty("randomBefore").GetUInt32(), animationTimeProvider: new AdvancingAnimationClock());
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray());
        var before = session.SnapshotBagComposition(); int mapLength = ItemStore.Word(nativeBefore, 0x480) * 192;
        byte[] nativeMap = nativeAfter.AsSpan(0xce2, mapLength).ToArray();
        if (!before.Bag.Single(entry => entry.Handle == handle).CanUse ||
            !session.Data.Slice(0xce2, mapLength).SequenceEqual(nativeBefore.AsSpan(0xce2, mapLength)) ||
            session.Data[0x4d1c] != nativeBefore[0x4d1c] || session.Data[0x4d1d] != nativeBefore[0x4d1d])
            throw new InvalidDataException("Phase Door scroll session does not start from the native fixture state.");

        var used = UseComponentItem(session, handle);
        bool nativeResultMatches = nativeAfter[0x4d1c] == session.Data[0x4d1c] && nativeAfter[0x4d1d] == session.Data[0x4d1d] &&
            nativeAfter[0x4d1e] == session.Data[0x4d1e] && nativeAfter[0x4d1f] == session.Data[0x4d1f] &&
            new[] { 0x3d84, 0x4be8, 0x4dde, 0x3cf6 }.All(offset => ItemStore.Word(nativeAfter, offset) == ItemStore.Word(session.Data, offset)) &&
            ItemStore.Read32(nativeAfter, 0x4eb2) == ItemStore.Read32(session.Data, 0x4eb2) &&
            ItemStore.Read32(nativeAfter, 0x3cfa) == ItemStore.Read32(session.Data, 0x3cfa) &&
            ItemStore.Word(nativeAfter, 0x4c56) == ItemStore.Word(session.Data, 0x4c56) &&
            nativeAfter[0x3d7c] == session.Data[0x3d7c] && session.Data.Slice(0xce2, mapLength).SequenceEqual(nativeMap);
        bool presentationMatches = trace.GetProperty("updateCalls").EnumerateArray().Select(call => call.GetInt32()).SequenceEqual([0x1234, 0x1234]) &&
            trace.GetProperty("animationCalls").GetArrayLength() == 0 && trace.GetProperty("messages").GetArrayLength() == 0;
        if (!nativeResultMatches || used.Message.Length != 0 || used.Clock - before.Clock != trace.GetProperty("clockAfter").GetUInt32() - trace.GetProperty("clockBefore").GetUInt32() ||
            used.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle) ||
            !used.Bag.Any(entry => entry.Handle == duplicate) || session.Data[0x3d7c] != (byte)(trace.GetProperty("knowledgeBefore").GetByte() | 0x40) ||
            ItemStore.Read32(session.Data, 0x4eb2) != trace.GetProperty("randomAfter").GetUInt32() || !presentationMatches)
            throw new InvalidDataException("Phase Door scroll relocation, RNG, map, identification, time or consumption differs from native.");

        // Preserve the original modified Phase Door input: its105/5 descriptor
        // now executes Shield regardless of the obsolete scroll subtype profile.
        byte[] malformed = item.ToArray(); malformed[16]++;
        CheckSupportedPropertyVariant(image, malformed);
    }

    static void CheckPhaseDoorScrollKnowledgeVariant(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 2 &&
            candidate.GetProperty("subtype").GetUInt16() == 6 && candidate.GetProperty("knowledgeByte").ValueKind == JsonValueKind.Number &&
            candidate.GetProperty("knowledgeByte").GetByte() == 0);
        uint factoryRandom = trace.GetProperty("factoryRandomBefore").GetUInt32();
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 6, 2, 0), definitions, spells, ref factoryRandom);
        item[9] = 0;
        JsonElement phaseDoor = trace.GetProperty("phaseDoor");
        byte[] nativeBefore = Convert.FromHexString(phaseDoor.GetProperty("before").GetProperty("data").GetString()!);
        byte[] nativeAfter = Convert.FromHexString(phaseDoor.GetProperty("after").GetProperty("data").GetString()!);
        int mapLength = ItemStore.Word(nativeBefore, 0x480) * 192;
        if (!item.SequenceEqual(Convert.FromHexString(trace.GetProperty("itemHex").GetString()!)) ||
            factoryRandom != trace.GetProperty("factoryRandomAfter").GetUInt32())
            throw new InvalidDataException("Phase Door knowledge-flag factory record differs from native trace.");

        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: trace.GetProperty("randomBefore").GetUInt32(), animationTimeProvider: new AdvancingAnimationClock());
        ushort handle = AttachItem(session, image, item);
        if (!session.SnapshotBagComposition().Bag.Single(entry => entry.Handle == handle).CanUse)
            throw new InvalidDataException("Phase Door knowledge-flag variant was not admitted.");
        uint clockBefore = session.SnapshotBagComposition().Clock;
        var used = UseComponentItem(session, handle);
        bool stateMatches = new[] { 0x3d84, 0x4be8, 0x4dde, 0x3cf6, 0x4d1c, 0x4d1e, 0x4c56 }
            .All(offset => ItemStore.Word(session.Data, offset) == ItemStore.Word(nativeAfter, offset)) &&
            ItemStore.Read32(session.Data, 0x4eb2) == ItemStore.Read32(nativeAfter, 0x4eb2) &&
            ItemStore.Read32(session.Data, 0x3cfa) == ItemStore.Read32(nativeAfter, 0x3cfa) &&
            session.Data.Slice(0xce2, mapLength).SequenceEqual(nativeAfter.AsSpan(0xce2, mapLength));
        if (!stateMatches || used.Message.Length != 0 || used.Bag.Any(entry => entry.Handle == handle) ||
            session.ItemRecords.ContainsKey(handle) || ItemStore.Read32(session.Data, 0x4eb2) != trace.GetProperty("randomAfter").GetUInt32() ||
            used.Clock - clockBefore != trace.GetProperty("clockAfter").GetUInt32() - trace.GetProperty("clockBefore").GetUInt32())
            throw new InvalidDataException("Phase Door knowledge-flag variant differs from native relocation, RNG, time or consumption.");
    }

    static void CheckGeneratedPhaseDoorScrollSessions(NeImage image, byte[] definitions, byte[] spells)
    {
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        foreach (var (level, file) in new[] { (3, "application-save-generated-level-episode-1.bin"),
                     (4, "application-save-generated-level4-episode-1.bin"), (5, "application-save-generated-level5-episode-1.bin") })
        {
            var session = OpeningGameSession.RestoreApplicationSave(image, File.ReadAllBytes(Path.Combine(evidence, file)), 0x12345678);
            uint factoryRandom = 0; byte[] item = ConsumableItemFactoryRules.Create(new(64, 6, 2, 0), definitions, spells, ref factoryRandom);
            ushort handle = AttachItem(session, image, item); var before = session.SnapshotBagComposition();
            uint randomBefore = ItemStore.Read32(session.Data, 0x4eb2);
            byte knowledgeBefore = session.Data[0x3d7c];
            ushort elapsed = ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
            byte[] mapBefore = session.Data.Slice(0xce2, 0x3000).ToArray();
            var used = UseComponentItem(session, handle);
            if (factoryRandom != 0 || !before.Bag.Single(entry => entry.Handle == handle).CanUse || used.Area != level ||
                used.X == before.X && used.Y == before.Y || used.Clock - before.Clock != elapsed ||
                ItemStore.Read32(session.Data, 0x4eb2) == randomBefore || session.Data.Slice(0xce2, 0x3000).SequenceEqual(mapBefore) ||
                session.Data[0x3d7c] != (byte)(knowledgeBefore | 0x40) || used.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle))
                throw new InvalidDataException($"Phase Door scroll did not relocate and consume cleanly on generated level{level}.");
        }
    }

    static void CheckSupportedPropertyVariant(NeImage image, byte[] item, uint rawCost = 100)
    {
        // Retain former profile-negative inputs as native-valid positive compositions.
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new OpeningCastingSelfTest.CastingClock(), animationTimeProvider: new AdvancingAnimationClock());
        ushort handle = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
        if (!before.Bag.Single(entry=>entry.Handle==handle).CanUse)
            throw new InvalidDataException("Recovered property-driven consumable still requires a factory profile.");
        var after = UseComponentItem(session, handle);
        for(int frame=0;after.Casting is {Phase:"animation",SpellIndex:1 or 5 or 9} detection&&frame<64;frame++)
            after=session.AdvanceCast(detection.Id,detection.Sequence);
        if (session.ItemRecords.ContainsKey(handle) || after.Clock != before.Clock + ActionCostRules.ScaleRatio(rawCost, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)))
            throw new InvalidDataException($"Recovered property variant {item[0]}/{item[1]} did not preserve consumption/action cost: retained={session.ItemRecords.ContainsKey(handle)} elapsed={after.Clock-before.Clock} factor={ItemStore.Word(session.Data,0x4d16)}/{ItemStore.Word(session.Data,0x4d14)}.");
    }

    static void CheckSupportedTargetVariant(NeImage image, byte[] item)
    {
        var session = new OpeningGameSession(image,[45,45,45,45],timeProvider:new OpeningCastingSelfTest.CastingClock(), animationTimeProvider: new AdvancingAnimationClock());
        ushort handle=AttachItem(session,image,item.ToArray());var before=session.SnapshotBagComposition();ushort mana=ItemStore.Word(session.Data,0x4d00);
        var after=UseComponentItem(session, handle);
        if (after.Casting is not { Phase:"target" } || after.Casting.SpellIndex!=ItemStore.Word(item,16) || session.ItemRecords.ContainsKey(handle) ||
            after.Clock!=before.Clock || ItemStore.Word(session.Data,0x32e)!=100 || ItemStore.Word(session.Data,0x4d00)!=mana)
            throw new InvalidDataException("Former105 target control did not consume immediately, preserve mana and defer only target time.");
    }

    static void CheckWaterPotionSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 1 &&
            candidate.GetProperty("subtype").GetUInt16() == 0 && candidate.GetProperty("knowledgeByte").ValueKind == JsonValueKind.Null);
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint random = 0;
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 0, 1, 0), definitions, spells, ref random);
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
        int knowledgeOffset = 0x3d6c; byte knowledge = session.Data[knowledgeOffset]; uint worldRandom = ItemStore.Read32(session.Data, 0x4eb2);
        uint beforeClock = before.Clock; byte[] dataBefore = session.Data.ToArray(); byte[] effectBefore = session.Data.Slice(0x4e1e, 10).ToArray();
        string message = OriginalTextRecovery.Read(image, 0x13c); var used = UseComponentItem(session, handle);
        int[] changedOffsets = Enumerable.Range(0, session.Data.Length).Where(offset => dataBefore[offset] != session.Data[offset]).ToArray();
        bool sessionMatches = random == trace.GetProperty("factoryRandomAfter").GetUInt32() &&
            item.SequenceEqual(Convert.FromHexString(trace.GetProperty("itemHex").GetString()!)) &&
            before.Bag.Single(entry => entry.Handle == handle).CanUse && used.Message == message &&
            session.Data[knowledgeOffset] == (byte)(knowledge | 1) && !used.Bag.Any(entry => entry.Handle == handle) &&
            !session.ItemRecords.ContainsKey(handle) && used.Bag.Single(entry => entry.Handle == duplicate).Name == "Distillation of Water" &&
            used.Clock - beforeClock == unchecked(trace.GetProperty("clockAfter").GetUInt32() - trace.GetProperty("clockBefore").GetUInt32()) &&
            ItemStore.Read32(session.Data, 0x4eb2) == worldRandom && session.Data.Slice(0x4e1e, 10).SequenceEqual(effectBefore) &&
            ItemStore.Word(session.Data, 0x4ce6) == ItemStore.Word(dataBefore, 0x4ce6) && changedOffsets.SequenceEqual([0x3cfa, 0x3d6c, 0x4c56]) &&
            session.Data[0x4c56] == (dataBefore[0x4c56] + 2) % 12;
        if (!sessionMatches) throw new InvalidDataException("Opening session Distillation of Water differs from native text, identification, consumption, time or unchanged effect/RNG state.");

        JsonElement knownTrace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 1 &&
            candidate.GetProperty("subtype").GetUInt16() == 0 && candidate.GetProperty("knowledgeByte").ValueKind == JsonValueKind.Number && candidate.GetProperty("knowledgeByte").GetByte() == 2);
        var knownSession = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint knownRandom = 0;
        byte[] knownItem = ConsumableItemFactoryRules.Create(new(64, 0, 1, 0), definitions, spells, ref knownRandom); knownItem[9] = 2;
        ushort knownHandle = AttachItem(knownSession, image, knownItem); var knownBefore = knownSession.SnapshotBagComposition(); uint knownRng = ItemStore.Read32(knownSession.Data, 0x4eb2);
        var knownUsed = UseComponentItem(knownSession, knownHandle);
        if (!knownItem.SequenceEqual(Convert.FromHexString(knownTrace.GetProperty("itemHex").GetString()!)) ||
            !knownBefore.Bag.Single(entry => entry.Handle == knownHandle).CanUse || knownUsed.Message != message ||
            knownUsed.Bag.Any(entry => entry.Handle == knownHandle) || knownSession.ItemRecords.ContainsKey(knownHandle) ||
            knownUsed.Clock - knownBefore.Clock != knownTrace.GetProperty("clockAfter").GetUInt32() - knownTrace.GetProperty("clockBefore").GetUInt32() ||
            ItemStore.Read32(knownSession.Data, 0x4eb2) != knownRng || (knownSession.Data[knowledgeOffset] & 1) == 0)
            throw new InvalidDataException("Known Water potion does not follow the native property-based item-use path.");

        var guarded = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); byte[] malformed = item.ToArray(); malformed[2]++;
        CheckSupportedPropertyVariant(image, malformed);
        malformed[8] |= 4; malformed[10] = 0x11; ItemStore.Put(malformed,12,0x13fe); CheckSupportedPropertyVariant(image, malformed); ItemStore.Put(malformed,12,0x1069);
        CheckSupportedPropertyVariant(image, malformed); // Preserve the former105/0 control as a recovered producer.
        ItemStore.Put(malformed,16,10);
        ushort malformedHandle = AttachItem(guarded, image, malformed);
        CheckIdentifyVariant(guarded, malformedHandle);
    }

    static void CheckResistanceMixtureSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        foreach (ushort subtype in new ushort[] { 30, 31, 32, 33 })
        {
            JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 1 &&
                candidate.GetProperty("subtype").GetUInt16() == subtype);
            var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint factoryRandom = trace.GetProperty("factoryRandomBefore").GetUInt32();
            byte[] item = ConsumableItemFactoryRules.Create(new(64, subtype, 1, 0), definitions, spells, ref factoryRandom);
            ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
            int knowledgeOffset = 0x3d6c + (subtype >> 3); byte knowledge = session.Data[knowledgeOffset]; uint random = ItemStore.Read32(session.Data, 0x4eb2);
            var used = UseComponentItem(session, handle); JsonElement expiry = trace.GetProperty("resistanceMixtureExpiry");
            JsonElement[] values = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
            ushort queue = ItemStore.Word(session.Data, 0x4ce6);
            bool sessionMatches = ResistancePotionRules.TryReadMixture(item, out _, out _) &&
                factoryRandom == trace.GetProperty("factoryRandomAfter").GetUInt32() && before.Bag.Single(entry => entry.Handle == handle).CanUse &&
                used.Message == string.Join("\r\n", trace.GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("text").GetString())) &&
                values.Select((value, index) => ItemStore.Word(session.Data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
                session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentBefore").GetString()!)) &&
                queue != 0 &&
                session.ItemRecords[queue].SequenceEqual(Convert.FromHexString(expiry.GetProperty("queueBeforeHex").GetString()!)) &&
                session.Data[knowledgeOffset] == (byte)(knowledge | (1 << (subtype & 7))) &&
                !used.Bag.Any(entry => entry.Handle == handle) && !session.ItemRecords.ContainsKey(handle) && used.Bag.Any(entry => entry.Handle == duplicate) &&
                used.Clock - before.Clock == unchecked(trace.GetProperty("clockAfter").GetUInt32() - trace.GetProperty("clockBefore").GetUInt32()) &&
                ItemStore.Read32(session.Data, 0x4eb2) == random;
            if (!sessionMatches) throw new InvalidDataException($"Opening session resistance-mixture subtype{subtype} differs from native use, both effects, expiry queue, identification, time, RNG or consumption.");
        }

        var guarded = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint seed = 0;
        byte[] malformed = ConsumableItemFactoryRules.Create(new(64, 30, 1, 0), definitions, spells, ref seed); malformed[16]++;
        if (ResistancePotionRules.TryReadMixture(malformed, out _, out _)) throw new InvalidDataException("Modified resistance-mixture record was admitted.");
        CheckSupportedPropertyVariant(image, malformed);
    }

    static void CheckInvisibilityPotionSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 1 &&
            candidate.GetProperty("subtype").GetUInt16() == 13);
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint random = 0;
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 13, 1, 0), definitions, spells, ref random);
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
        int knowledgeOffset = 0x3d6c + (13 >> 3); byte knowledge = session.Data[knowledgeOffset]; uint worldRandom = ItemStore.Read32(session.Data, 0x4eb2);
        var used = UseComponentItem(session, handle); JsonElement[] values = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
        bool stateMatches = values.Length == 22 && values.Select((value, index) => ItemStore.Word(session.Data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(trace.GetProperty("invisibilityExpiry").GetProperty("currentBefore").GetString()!));
        bool sessionMatches = random == 0 && before.Bag.Single(entry => entry.Handle == handle).CanUse && stateMatches && used.Message == "" &&
            session.Data[knowledgeOffset] == (byte)(knowledge | (1 << (13 & 7))) && !used.Bag.Any(entry => entry.Handle == handle) &&
            !session.ItemRecords.ContainsKey(handle) && used.Clock - before.Clock == 100 && ItemStore.Read32(session.Data, 0x4eb2) == worldRandom &&
            used.Bag.Single(entry => entry.Handle == duplicate).Name == "Distillation of Invisibility";
        if (!sessionMatches) throw new InvalidDataException("Opening session Potion of Invisibility differs from native state, identification, time or consumption.");

        byte[] propertyVariant = item.ToArray(); Array.Resize(ref propertyVariant, 52);
        BinaryPrimitives.WriteUInt32LittleEndian(propertyVariant.AsSpan(2), 0x12345678);
        propertyVariant[9] = 3; propertyVariant[10] = 0x42; propertyVariant[51] = 0xa5;
        var variantSession = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock());
        ushort variantHandle = AttachItem(variantSession, image, propertyVariant);
        var variantBefore = variantSession.SnapshotBagComposition(); uint variantRandom = ItemStore.Read32(variantSession.Data, 0x4eb2);
        var variantUsed = UseComponentItem(variantSession, variantHandle);
        if (!variantBefore.Bag.Single(entry => entry.Handle == variantHandle).CanUse || variantUsed.Message != "" ||
            !variantUsed.Bag.All(entry => entry.Handle != variantHandle) || variantSession.ItemRecords.ContainsKey(variantHandle) ||
            variantUsed.Clock - variantBefore.Clock != 100 || ItemStore.Read32(variantSession.Data, 0x4eb2) != variantRandom ||
            !variantSession.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(trace.GetProperty("invisibilityExpiry").GetProperty("currentBefore").GetString()!)))
            throw new InvalidDataException("Property-equivalent Potion of Invisibility did not apply and consume its two effect records.");

        var guarded = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); byte[] malformed = item.ToArray(); malformed[14]++;
        if (InvisibilityPotionRules.Matches(malformed)) throw new InvalidDataException("Modified Invisibility potion record was admitted.");
        byte[] invalidCapacity = item.ToArray(); invalidCapacity[10] = 0x12;
        byte[] truncatedStorage = item.ToArray(); truncatedStorage[10] = 0x42;
        if (InvisibilityPotionRules.Matches(invalidCapacity) || InvisibilityPotionRules.Matches(truncatedStorage))
            throw new InvalidDataException("Malformed Invisibility potion effect storage was admitted.");
        CheckSupportedPropertyVariant(image, malformed);
    }

    static void CheckTrueSightPotionSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 1 &&
            candidate.GetProperty("subtype").GetUInt16() == 9 && candidate.GetProperty("knowledgeByte").ValueKind == JsonValueKind.Null &&
            candidate.TryGetProperty("itemValueOverride", out var value) && value.ValueKind == JsonValueKind.Number);
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint random = 0;
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 9, 1, 0), definitions, spells, ref random);
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), trace.GetProperty("itemValueOverride").GetUInt32());
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
        int knowledgeOffset = 0x3d6c + (9 >> 3); byte knowledge = session.Data[knowledgeOffset]; uint worldRandom = ItemStore.Read32(session.Data, 0x4eb2);
        var used = UseComponentItem(session, handle); JsonElement[] values = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
        bool stateMatches = values.Length == 22 && values.Select((value, index) => ItemStore.Word(session.Data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(trace.GetProperty("trueSightExpiry").GetProperty("currentBefore").GetString()!));
        string knownName = TableItemNameRecovery.ReadBaseName(image, session.ItemRecords[duplicate], session.Data);
        bool sessionMatches = random == 0 && before.Bag.Single(entry => entry.Handle == handle).CanUse && stateMatches && used.Message.Length == 0 &&
            session.Data[knowledgeOffset] == (byte)(knowledge | (1 << (9 & 7))) && !used.Bag.Any(entry => entry.Handle == handle) &&
            !session.ItemRecords.ContainsKey(handle) && used.Clock - before.Clock == 100 && ItemStore.Read32(session.Data, 0x4eb2) == worldRandom &&
            used.Bag.Single(entry => entry.Handle == duplicate).Name == knownName && knownName != "A Potion";
        if (!sessionMatches) throw new InvalidDataException("Opening session True Sight potion differs from native effect, expiry, identification, time or consumption.");

        var guarded = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); byte[] malformed = item.ToArray(); malformed[14]++;
        CheckSupportedPropertyVariant(image, malformed);
    }

    static void CheckGainLevelProgression(JsonElement trace)
    {
        var data = new byte[65536]; PrepareGainLevelData(data, trace, nativeSpellTable: true);
        uint target = ExperienceRules.Threshold(ItemStore.Word(data, 0x4d04), ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xae));
        var progress = new ExperienceProgress(data, unchecked(target - ItemStore.Read32(data, 0x4d06)), _ => { });
        bool matches = progress.IsComplete && progress.Level == trace.GetProperty("playerLevelAfter").GetUInt16() &&
            ItemStore.Read32(data, 0x4d06) == trace.GetProperty("experienceAfter").GetUInt32() &&
            ItemStore.Read32(data, 0x4d0a) == trace.GetProperty("bestExperienceAfter").GetUInt32() &&
            ItemStore.Word(data, 0x4cfc) == trace.GetProperty("healthAfter").GetUInt16() &&
            ItemStore.Word(data, 0x4cfe) == trace.GetProperty("maximumHealthAfter").GetUInt16() &&
            unchecked((short)ItemStore.Word(data, 0x4d00)) == trace.GetProperty("manaAfter").GetInt16() &&
            unchecked((short)ItemStore.Word(data, 0x4d02)) == trace.GetProperty("maximumManaAfter").GetInt16() &&
            ItemStore.Read32(data, 0x4eb2) == trace.GetProperty("randomAfter").GetUInt32() &&
            data.AsSpan(0x63a, 432).SequenceEqual(Convert.FromHexString(trace.GetProperty("spellTableAfterHex").GetString()!)) &&
            data.AsSpan(0x81c, 20).SequenceEqual(Convert.FromHexString(trace.GetProperty("learnedSlotsAfterHex").GetString()!));
        if (!matches) throw new InvalidDataException("Potion of Gain Level experience, statistics, spell costs or RNG differ from native 1058:1320/1398.");
    }

    static void CheckHeroismPotionSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 1 &&
            candidate.GetProperty("subtype").GetUInt16() == 14 && candidate.GetProperty("heroismInitial").GetInt32() == 0 &&
            candidate.GetProperty("knowledgeByte").ValueKind == JsonValueKind.Null &&
            (!candidate.TryGetProperty("itemValueOverride", out var value) || value.ValueKind == JsonValueKind.Null));
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint random = 0;
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 14, 1, 0), definitions, spells, ref random);
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
        int knowledgeOffset = 0x3d6c + (14 >> 3); byte knowledge = session.Data[knowledgeOffset]; uint worldRandom = ItemStore.Read32(session.Data, 0x4eb2);
        var used = UseComponentItem(session, handle); JsonElement[] values = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
        string knownName = TableItemNameRecovery.ReadBaseName(image, session.ItemRecords[duplicate], session.Data);
        bool sessionMatches = random == trace.GetProperty("factoryRandomAfter").GetUInt32() && before.Bag.Single(entry => entry.Handle == handle).CanUse &&
            used.Message.Length == 0 && values.Select((value, index) => ItemStore.Word(session.Data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) &&
            session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(trace.GetProperty("heroismExpiry").GetProperty("currentBefore").GetString()!)) &&
            session.Data[knowledgeOffset] == (byte)(knowledge | (1 << (14 & 7))) && knownName == "Distillation of Heroism" &&
            used.Bag.Single(entry => entry.Handle == duplicate).Name == knownName && !used.Bag.Any(entry => entry.Handle == handle) &&
            !session.ItemRecords.ContainsKey(handle) && used.Clock - before.Clock == 100 && ItemStore.Read32(session.Data, 0x4eb2) == worldRandom;
        if (!sessionMatches) throw new InvalidDataException("Opening session Heroism potion differs from native status, timer, identification, time or consumption.");

        var guarded = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); byte[] malformed = item.ToArray(); malformed[14]++;
        CheckSupportedPropertyVariant(image, malformed);
    }

    static void CheckSpeedPotionSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 1 &&
            candidate.GetProperty("subtype").GetUInt16() == 15 && candidate.GetProperty("knowledgeByte").ValueKind == JsonValueKind.Null &&
            candidate.TryGetProperty("itemValueOverride", out var value) && value.ValueKind == JsonValueKind.Number);
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint factoryRandom = trace.GetProperty("factoryRandomBefore").GetUInt32();
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 15, 1, 0), definitions, spells, ref factoryRandom);
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), trace.GetProperty("itemValueOverride").GetUInt32());
        if (!IsSpeedPotionRecord(item) || !item.SequenceEqual(Convert.FromHexString(trace.GetProperty("itemHex").GetString()!)) ||
            factoryRandom != trace.GetProperty("factoryRandomAfter").GetUInt32())
            throw new InvalidDataException("Speed potion property variant did not match the original factory record and native value input.");
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
        int knowledgeOffset = 0x3d6c + (15 >> 3); byte knowledge = session.Data[knowledgeOffset]; uint worldRandom = ItemStore.Read32(session.Data, 0x4eb2);
        ushort speedBefore = ItemStore.Word(session.Data, 0x4d14);
        var used = UseComponentItem(session, handle); JsonElement expiry = trace.GetProperty("speedExpiry");
        bool sessionMatches = factoryRandom == trace.GetProperty("factoryRandomAfter").GetUInt32() &&
            before.Bag.Single(entry => entry.Handle == handle).CanUse && speedBefore == trace.GetProperty("speedInitial").GetUInt16() &&
            used.Message == trace.GetProperty("messages")[0].GetProperty("text").GetString() &&
            ItemStore.Word(session.Data, 0x4d14) == expiry.GetProperty("divisorBefore").GetUInt16() &&
            session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentBefore").GetString()!)) &&
            session.Data[knowledgeOffset] == (byte)(knowledge | (1 << (15 & 7))) &&
            used.Bag.Single(entry => entry.Handle == duplicate).Name == "Elixir of Speed" &&
            !used.Bag.Any(entry => entry.Handle == handle) && !session.ItemRecords.ContainsKey(handle) &&
            used.Clock - before.Clock == unchecked(trace.GetProperty("clockAfter").GetUInt32() - trace.GetProperty("clockBefore").GetUInt32()) &&
            ItemStore.Read32(session.Data, 0x4eb2) == worldRandom;
        if (!sessionMatches) throw new InvalidDataException("Opening session Elixir of Speed differs from native divisor, timer, message, identification, 66-unit cost, RNG or consumption.");

        var guarded = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); byte[] malformed = item.ToArray(); malformed[14]++;
        CheckSupportedPropertyVariant(image, malformed);
    }

    static bool IsGainLevelPotionRecord(ReadOnlySpan<byte> item) => item.Length == 22 && item[0] == 1 && item[1] == 42 &&
        item[8] == 0x54 && (item[9] & ~2) == 0 && item[10] == 0x11 && item[11] == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x1067 && BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 1 && BinaryPrimitives.ReadUInt16LittleEndian(item[18..]) == 1 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[20..]) == 0;

    static bool IsHeroismPotionRecord(ReadOnlySpan<byte> item) => item.Length == 42 && item[0] == 1 && item[1] == 14 &&
        item[8] == 0x54 && (item[9] & ~2) == 0 && item[10] == 0x32 && item[11] == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x903d && BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0x78 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 0xffff && item[18..22].IndexOfAnyExcept((byte)0) < 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[22..]) == 0x103d && BinaryPrimitives.ReadUInt16LittleEndian(item[24..]) == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[26..]) == 1 && item[28..].IndexOfAnyExcept((byte)0) < 0;

    static bool IsSpeedPotionRecord(ReadOnlySpan<byte> item) => item.Length == 42 && item[0] == 1 && item[1] == 15 &&
        item[8] == 0x54 && (item[9] & ~2) == 0 && item[10] == 0x32 && item[11] == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x903c && BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0x78 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 0xffce && item[18..22].IndexOfAnyExcept((byte)0) < 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[22..]) == 0x103c && BinaryPrimitives.ReadUInt16LittleEndian(item[24..]) == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[26..]) == 0x32 && item[28..].IndexOfAnyExcept((byte)0) < 0;

    static void CheckHeroismValueVariantSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 1 &&
            candidate.GetProperty("subtype").GetUInt16() == 14 && candidate.TryGetProperty("itemValueOverride", out var value) && value.ValueKind == JsonValueKind.Number);
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint factoryRandom = trace.GetProperty("factoryRandomBefore").GetUInt32();
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 14, 1, 0), definitions, spells, ref factoryRandom);
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), trace.GetProperty("itemValueOverride").GetUInt32());
        if (!IsHeroismPotionRecord(item) || !item.SequenceEqual(Convert.FromHexString(trace.GetProperty("itemHex").GetString()!)) ||
            factoryRandom != trace.GetProperty("factoryRandomAfter").GetUInt32())
            throw new InvalidDataException("Heroism property variant did not match the original factory record and native value input.");
        ushort handle = AttachItem(session, image, item); var before = session.SnapshotBagComposition(); var used = UseComponentItem(session, handle);
        JsonElement[] values = trace.GetProperty("resistanceValuesAfter").EnumerateArray().ToArray();
        if (!before.Bag.Single(entry => entry.Handle == handle).CanUse || used.Message.Length != 0 ||
            !values.Select((value, index) => ItemStore.Word(session.Data, 0x4918 + index * 2) == value.GetUInt16()).All(match => match) ||
            !session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(trace.GetProperty("heroismExpiry").GetProperty("currentBefore").GetString()!)) ||
            (session.Data[0x3d6c + (14 >> 3)] & (1 << (14 & 7))) == 0 || used.Bag.Any(entry => entry.Handle == handle) ||
            session.ItemRecords.ContainsKey(handle) || used.Clock - before.Clock != 100 ||
            ItemStore.Read32(session.Data, 0x4eb2) != trace.GetProperty("randomAfter").GetUInt32())
            throw new InvalidDataException("Heroism property variant differs from native status, timer, identification, consumption, time or RNG.");
    }

    static void CheckGainLevelValueVariantSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 1 &&
            candidate.GetProperty("subtype").GetUInt16() == 42 && candidate.TryGetProperty("itemValueOverride", out var value) && value.ValueKind == JsonValueKind.Number);
        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: trace.GetProperty("randomBefore").GetUInt32(), animationTimeProvider: new AdvancingAnimationClock());
        PrepareGainLevelData(session.Data, trace, nativeSpellTable: true);
        uint factoryRandom = trace.GetProperty("factoryRandomBefore").GetUInt32();
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 42, 1, 0), definitions, spells, ref factoryRandom);
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), trace.GetProperty("itemValueOverride").GetUInt32());
        if (!IsGainLevelPotionRecord(item) || !item.SequenceEqual(Convert.FromHexString(trace.GetProperty("itemHex").GetString()!)) ||
            factoryRandom != trace.GetProperty("factoryRandomAfter").GetUInt32())
            throw new InvalidDataException("Gain Level property variant did not match the original factory record and native value input.");
        ushort handle = AttachItem(session, image, item); var before = session.SnapshotBagComposition(); var used = UseComponentItem(session, handle);
        if (!before.Bag.Single(entry => entry.Handle == handle).CanUse || used.SpellChoice is not null ||
            used.Level != trace.GetProperty("playerLevelAfter").GetUInt16() || ItemStore.Read32(session.Data, 0x4d06) != trace.GetProperty("experienceAfter").GetUInt32() ||
            ItemStore.Read32(session.Data, 0x4d0a) != trace.GetProperty("bestExperienceAfter").GetUInt32() ||
            used.Health != trace.GetProperty("healthAfter").GetUInt16() || used.MaximumHealth != trace.GetProperty("maximumHealthAfter").GetUInt16() ||
            used.Mana != trace.GetProperty("manaAfter").GetInt16() || used.MaximumMana != trace.GetProperty("maximumManaAfter").GetInt16() ||
            ItemStore.Read32(session.Data, 0x4eb2) != trace.GetProperty("randomAfter").GetUInt32() ||
            (session.Data[0x3d6c + (42 >> 3)] & (1 << (42 & 7))) == 0 || used.Bag.Any(entry => entry.Handle == handle) ||
            session.ItemRecords.ContainsKey(handle) || used.Clock - before.Clock != 100 || used.Message != trace.GetProperty("messages")[0].GetProperty("text").GetString())
            throw new InvalidDataException("Gain Level item property variant differs from native progression, consumption, message or action time.");
    }

    static void CheckGainLevelSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 1 &&
            candidate.GetProperty("subtype").GetUInt16() == 42 && candidate.GetProperty("knowledgeByte").ValueKind == JsonValueKind.Null &&
            (!candidate.TryGetProperty("itemValueOverride", out var value) || value.ValueKind == JsonValueKind.Null));
        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: trace.GetProperty("randomBefore").GetUInt32(), animationTimeProvider: new AdvancingAnimationClock());
        PrepareGainLevelData(session.Data, trace, nativeSpellTable: true);
        uint factoryRandom = trace.GetProperty("factoryRandomBefore").GetUInt32();
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 42, 1, 0), definitions, spells, ref factoryRandom);
        if (!item.SequenceEqual(Convert.FromHexString(trace.GetProperty("itemHex").GetString()!)) || factoryRandom != trace.GetProperty("factoryRandomAfter").GetUInt32())
            throw new InvalidDataException("Potion of Gain Level factory record or RNG differs from native.");
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
        int knowledgeOffset = 0x3d6c + (42 >> 3); byte knowledge = session.Data[knowledgeOffset];
        var used = UseComponentItem(session, handle);
        bool matches = before.Bag.Single(entry => entry.Handle == handle).CanUse && used.Message == trace.GetProperty("messages")[0].GetProperty("text").GetString() &&
            used.SpellChoice is null && used.Level == trace.GetProperty("playerLevelAfter").GetUInt16() &&
            ItemStore.Read32(session.Data, 0x4d06) == trace.GetProperty("experienceAfter").GetUInt32() &&
            ItemStore.Read32(session.Data, 0x4d0a) == trace.GetProperty("bestExperienceAfter").GetUInt32() &&
            ItemStore.Word(session.Data, 0x4cfc) == trace.GetProperty("healthAfter").GetUInt16() &&
            ItemStore.Word(session.Data, 0x4cfe) == trace.GetProperty("maximumHealthAfter").GetUInt16() &&
            unchecked((short)ItemStore.Word(session.Data, 0x4d00)) == trace.GetProperty("manaAfter").GetInt16() &&
            unchecked((short)ItemStore.Word(session.Data, 0x4d02)) == trace.GetProperty("maximumManaAfter").GetInt16() &&
            ItemStore.Read32(session.Data, 0x4eb2) == trace.GetProperty("randomAfter").GetUInt32() &&
            session.Data.Slice(0x63a, 432).SequenceEqual(Convert.FromHexString(trace.GetProperty("spellTableAfterHex").GetString()!)) &&
            session.Data.Slice(0x81c, 20).SequenceEqual(Convert.FromHexString(trace.GetProperty("learnedSlotsAfterHex").GetString()!)) &&
            session.Data[knowledgeOffset] == (byte)(knowledge | (1 << (42 & 7))) && !used.Bag.Any(entry => entry.Handle == handle) &&
            !session.ItemRecords.ContainsKey(handle) && used.Clock - before.Clock == 100 && used.Bag.Any(entry => entry.Handle == duplicate);
        if (!matches) throw new InvalidDataException("Opening session Potion of Gain Level differs from native progression, message, identification, time or consumption.");

        var pending = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: trace.GetProperty("randomBefore").GetUInt32(), animationTimeProvider: new AdvancingAnimationClock());
        PrepareGainLevelData(pending.Data, trace, nativeSpellTable: false);
        uint pendingFactoryRandom = 0; byte[] pendingItem = ConsumableItemFactoryRules.Create(new(64, 42, 1, 0), definitions, spells, ref pendingFactoryRandom);
        ushort pendingHandle = AttachItem(pending, image, pendingItem); var pendingBefore = pending.SnapshotBagComposition();
        int pendingKnowledgeOffset = 0x3d6c + (42 >> 3); byte pendingKnowledge = pending.Data[pendingKnowledgeOffset];
        var waiting = UseComponentItem(pending, pendingHandle);
        if (waiting.SpellChoice is null || waiting.SpellChoice.Choices.Length == 0 || waiting.Clock != pendingBefore.Clock ||
            !waiting.Bag.Any(entry => entry.Handle == pendingHandle) || !pending.ItemRecords.ContainsKey(pendingHandle) ||
            pending.Data[pendingKnowledgeOffset] != pendingKnowledge || ItemStore.Read32(pending.Data, 0x4d0a) != trace.GetProperty("bestExperienceBefore").GetUInt32())
            throw new InvalidDataException("Potion of Gain Level did not pause item identification, consumption and time at the native spell-choice boundary.");
        var completed = pending.ChooseSpell(waiting.SpellChoice.Choices[0].Index);
        if (completed.SpellChoice is not null || !completed.Message.Contains(trace.GetProperty("messages")[0].GetProperty("text").GetString()!, StringComparison.Ordinal) ||
            completed.Clock - pendingBefore.Clock != 100 || completed.Bag.Any(entry => entry.Handle == pendingHandle) || pending.ItemRecords.ContainsKey(pendingHandle) ||
            (pending.Data[pendingKnowledgeOffset] & (1 << (42 & 7))) == 0 || ItemStore.Read32(pending.Data, 0x4d0a) != trace.GetProperty("experienceAfter").GetUInt32())
            throw new InvalidDataException("Potion of Gain Level did not finish its deferred item action after the spell choice.");

        byte[] modified = item.ToArray(); modified[14]++;
        var variant = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock());
        PrepareGainLevelData(variant.Data, trace, nativeSpellTable: false);
        ushort variantHandle = AttachItem(variant, image, modified);
        if (!variant.SnapshotBagComposition().Bag.Single(entry => entry.Handle == variantHandle).CanUse)
            throw new InvalidDataException("Gain Level descriptor with ignored arguments was not offered as usable.");
        var variantWaiting = UseComponentItem(variant, variantHandle);
        if (variantWaiting.SpellChoice is null || ItemStore.Word(variant.Data, 0x4c28) != variantHandle)
            throw new InvalidDataException("Gain Level descriptor did not preserve its item owner through spell choice.");
        var variantComplete = variant.ChooseSpell(variantWaiting.SpellChoice.Choices[0].Index);
        if (variantComplete.SpellChoice is not null || variant.ItemRecords.ContainsKey(variantHandle) ||
            ItemStore.Word(variant.Data, 0x4c28) != 0 || ItemStore.Read32(variant.Data, 0x4d06) != trace.GetProperty("experienceAfter").GetUInt32())
            throw new InvalidDataException("Gain Level descriptor with ignored arguments did not complete its deferred item action.");

        var clock = new OpeningCastingSelfTest.CastingClock();
        var ordered = new OpeningGameSession(image, [45,45,45,45], randomSeed: 0x12345678, timeProvider: clock);
        const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var orderedItems = (ItemStore)typeof(OpeningGameSession).GetField("items", fields)!.GetValue(ordered)!;
        byte[] compound = item[..12].Concat(new byte[30]).ToArray(); compound[10] = 0x33;
        ItemStore.Put(compound,12,0x1067); ItemStore.Put(compound,16,0xffff); ItemStore.Put(compound,18,0x1234);
        ItemStore.Put(compound,22,0x1067); ItemStore.Put(compound,26,37); ItemStore.Put(compound,30,0xabcd);
        ItemStore.Put(compound,32,0x1065);
        ushort orderedHandle = orderedItems.Allocate(compound);
        if (!orderedItems.InsertPlayer(7,orderedHandle)) throw new InvalidDataException("Gain Level hand setup failed.");
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "ordered-gain-level.sav"), ordered.EncodeApplicationSave());
        var initial = ordered.Snapshot(); var step = ordered.UseSelection(7);
        int choices = 0;
        while (step.SpellChoice is { } choice && choices++ < 16) step = ordered.ChooseSpell(choice.Choices[0].Index);
        if (step.SpellChoice is not null || choices < 2 || step.Level != initial.Level+2 ||
            ordered.ItemRecords.ContainsKey(orderedHandle) || ItemStore.Word(ordered.Data,0x4c28) != 0 || step.Clock-initial.Clock != 100)
            throw new InvalidDataException("Ordered Gain Level descriptors did not resume twice before their shared caller tail.");

    }

    static void PrepareGainLevelData(Span<byte> data, JsonElement trace, bool nativeSpellTable)
    {
        ItemStore.Put(data, 0x4d04, trace.GetProperty("playerLevelBefore").GetUInt16());
        ItemStore.Put32(data, 0x4d06, trace.GetProperty("experienceBefore").GetUInt32());
        ItemStore.Put32(data, 0x4d0a, trace.GetProperty("bestExperienceBefore").GetUInt32());
        ItemStore.Put(data, 0x4cfc, trace.GetProperty("healthBefore").GetUInt16());
        ItemStore.Put(data, 0x4cfe, trace.GetProperty("maximumHealth").GetUInt16());
        ItemStore.Put(data, 0x4d00, unchecked((ushort)trace.GetProperty("manaBefore").GetInt16()));
        ItemStore.Put(data, 0x4d02, unchecked((ushort)trace.GetProperty("maximumMana").GetInt16()));
        ItemStore.Put(data, 0x4c60, trace.GetProperty("pricingLevel").GetUInt16());
        ItemStore.Put(data, 0xae, trace.GetProperty("difficulty").GetUInt16());
        Convert.FromHexString(trace.GetProperty("progressionStatsBeforeHex").GetString()!).CopyTo(data[0x4cec..]);
        ItemStore.Put32(data, 0x4eb2, trace.GetProperty("randomBefore").GetUInt32());
        if (!nativeSpellTable) return;
        Convert.FromHexString(trace.GetProperty("spellTableBeforeHex").GetString()!).CopyTo(data[0x63a..]);
        Convert.FromHexString(trace.GetProperty("learnedSlotsBeforeHex").GetString()!).CopyTo(data[0x81c..]);
    }

    static void CheckAttributePotionSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        foreach (ushort subtype in new ushort[] { 34, 35, 36, 37, 38, 39, 40, 41 })
        {
            JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate =>
                candidate.GetProperty("kind").GetByte() == 1 && candidate.GetProperty("subtype").GetUInt16() == subtype);
            var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint factoryRandom = 0;
            byte[] item = ConsumableItemFactoryRules.Create(new(64, subtype, 1, 0), definitions, spells, ref factoryRandom);
            ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray());
            Convert.FromHexString(trace.GetProperty("attributesBeforeHex").GetString()!).CopyTo(session.Data[0x4ce8..]);
            ushort player = ItemStore.Word(session.Data, 0x4dea);
            ItemStore.Put32(session.ItemRecords[player], 20, trace.GetProperty("playerCapacityBefore").GetUInt32());
            var before = session.SnapshotBagComposition(); int knowledgeOffset = 0x3d6c + (subtype >> 3);
            byte knowledge = session.Data[knowledgeOffset]; uint random = ItemStore.Read32(session.Data, 0x4eb2);
            var used = UseComponentItem(session, handle); byte[] nativeAfter = Convert.FromHexString(trace.GetProperty("attributesAfterHex").GetString()!);
            string knownName = TableItemNameRecovery.ReadBaseName(image, session.ItemRecords[duplicate], session.Data);
            if (factoryRandom != 0 || !before.Bag.Single(entry => entry.Handle == handle).CanUse ||
                !session.Data.Slice(0x4ce8, nativeAfter.Length).SequenceEqual(nativeAfter) ||
                ItemStore.Read32(session.ItemRecords[player], 20) != trace.GetProperty("playerCapacityAfter").GetUInt32() ||
                used.Message != AttributePotionMessage(image, trace.GetProperty("attributeIndex").GetInt32(), trace.GetProperty("attributeDelta").GetInt32()) ||
                before.Bag.Single(entry => entry.Handle == duplicate).Name != "A Potion" || used.Bag.Single(entry => entry.Handle == duplicate).Name != knownName ||
                session.Data[knowledgeOffset] != (byte)(knowledge | (1 << (subtype & 7))) || used.Bag.Any(entry => entry.Handle == handle) ||
                session.ItemRecords.ContainsKey(handle) || used.Clock - before.Clock != ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)) ||
                ItemStore.Read32(session.Data, 0x4eb2) != random)
                throw new InvalidDataException($"Opening session attribute potion subtype{subtype} differs from native effect, capacity, message, identification, consumption or time.");
        }
        var guarded = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint guardedRandom = 0;
        byte[] altered = ConsumableItemFactoryRules.Create(new(64, 34, 1, 0), definitions, spells, ref guardedRandom); altered[16]++;
        CheckSupportedPropertyVariant(image, altered); ItemStore.Put(altered,12,0x13fe); CheckSupportedPropertyVariant(image, altered); ItemStore.Put(altered,12,0x1069);
        ushort malformed = AttachItem(guarded, image, altered); byte[] dataBefore = guarded.Data.ToArray();
        var recordsBefore = guarded.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()); bool refused = false;
        try { UseComponentItem(guarded, malformed); }
        catch (NotSupportedException error) when (error.Message == "This item-use effect is still being reconstructed.") { refused = true; }
        if (!refused || guarded.SnapshotBagComposition().Bag.Single(entry => entry.Handle == malformed).CanUse || !guarded.Data.SequenceEqual(dataBefore) ||
            recordsBefore.Any(pair => !guarded.ItemRecords.TryGetValue(pair.Key, out var record) || !record.SequenceEqual(pair.Value)))
            throw new InvalidDataException("Altered attribute potion did not refuse before mutation.");
    }

    static void CheckSingleAttributeRestoreSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        foreach (ushort subtype in new ushort[] { 23, 24, 25, 26 })
        {
            JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate =>
                candidate.GetProperty("kind").GetByte() == 1 && candidate.GetProperty("subtype").GetUInt16() == subtype &&
                candidate.GetProperty("restoredAttribute").GetInt32() == subtype - 23 &&
                candidate.GetProperty("modifier4").EnumerateArray().Any(value => value.GetInt32() < 0) &&
                candidate.GetProperty("modifiers").EnumerateArray().Any(value => value.GetInt32() < 0));
            var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint random = 0;
            byte[] item = ConsumableItemFactoryRules.Create(new(64, subtype, 1, 0), definitions, spells, ref random);
            ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray());
            Convert.FromHexString(trace.GetProperty("attributesBeforeHex").GetString()!).CopyTo(session.Data[0x4ce8..]);
            ushort player = ItemStore.Word(session.Data, 0x4dea);
            ItemStore.Put32(session.ItemRecords[player], 20, trace.GetProperty("playerCapacityBefore").GetUInt32());
            var before = session.SnapshotBagComposition(); int knowledgeOffset = 0x3d6c + (subtype >> 3);
            byte knowledge = session.Data[knowledgeOffset]; uint worldRandom = ItemStore.Read32(session.Data, 0x4eb2);
            string expectedMessage = string.Join("\r\n", trace.GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("text").GetString()));
            var used = UseComponentItem(session, handle); byte[] nativeAfter = Convert.FromHexString(trace.GetProperty("attributesAfterHex").GetString()!);
            string knownName = TableItemNameRecovery.ReadBaseName(image, session.ItemRecords[duplicate], session.Data);
            bool attributesMatch = session.Data.Slice(0x4ce8, nativeAfter.Length).SequenceEqual(nativeAfter);
            bool capacityMatches = ItemStore.Read32(session.ItemRecords[player], 20) == trace.GetProperty("playerCapacityAfter").GetUInt32();
            bool messageMatches = used.Message == expectedMessage;
            bool identificationMatches = before.Bag.Single(entry => entry.Handle == duplicate).Name == "A Potion" && used.Bag.Single(entry => entry.Handle == duplicate).Name == knownName &&
                session.Data[knowledgeOffset] == (byte)(knowledge | (1 << (subtype & 7)));
            bool consumptionMatches = !used.Bag.Any(entry => entry.Handle == handle) && !session.ItemRecords.ContainsKey(handle);
            bool timeMatches = used.Clock - before.Clock == ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
            if (random != 0 || !before.Bag.Single(entry => entry.Handle == handle).CanUse || !attributesMatch || !capacityMatches ||
                !messageMatches || !identificationMatches || !consumptionMatches || !timeMatches || ItemStore.Read32(session.Data, 0x4eb2) != worldRandom)
                throw new InvalidDataException($"Opening session attribute-restoration potion subtype{subtype} differs from native: attributes={attributesMatch}, capacity={capacityMatches}, message={messageMatches} ('{used.Message}' vs '{expectedMessage}'), identification={identificationMatches}, consumed={consumptionMatches}, time={used.Clock - before.Clock}/{ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14))}.");
        }

        var restoreSession = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint factoryRandom = 0;
        byte[] itemToUse = ConsumableItemFactoryRules.Create(new(64, 23, 1, 0), definitions, spells, ref factoryRandom);
        ushort restoreHandle = AttachItem(restoreSession, image, itemToUse);
        restoreSession.Data[0x4cf0] = unchecked((byte)-3); restoreSession.Data[0x4cf4] = unchecked((byte)-5); restoreSession.Data[0x4cf5] = unchecked((byte)-1);
        var beforeUse = restoreSession.SnapshotBagComposition(); var restoredUse = UseComponentItem(restoreSession, restoreHandle);
        string restoreMessage = AttributePotionMessage(image, 0, 4);
        if (restoreSession.Data[0x4cf0] != 0 || restoreSession.Data[0x4cf4] != 0 || restoreSession.Data[0x4cf5] != 255 ||
            restoredUse.Message != string.Join("\r\n", restoreMessage, restoreMessage) ||
            restoredUse.Clock - beforeUse.Clock != ActionCostRules.ScaleRatio(100, ItemStore.Word(restoreSession.Data, 0x4d16), ItemStore.Word(restoreSession.Data, 0x4d14)) ||
            restoredUse.Bag.Any(entry => entry.Handle == restoreHandle) || restoreSession.ItemRecords.ContainsKey(restoreHandle))
            throw new InvalidDataException("Single-attribute restore with an unrelated negative Modifier2 did not match use, time, message, consumption or attribute state.");

        var malformed = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint malformedRandom = 0;
        byte[] changedItem = ConsumableItemFactoryRules.Create(new(64, 23, 1, 0), definitions, spells, ref malformedRandom); changedItem[16]++;
        CheckSupportedPropertyVariant(image, changedItem);
    }

    static void CheckAttributeRestoreSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate =>
            candidate.GetProperty("kind").GetByte() == 1 && candidate.GetProperty("subtype").GetUInt16() == 29 &&
            candidate.GetProperty("modifiers").EnumerateArray().Select(value => value.GetInt32()).SequenceEqual(new[] { 0, -30, 0, 0 }) &&
            candidate.TryGetProperty("itemValueOverride", out var value) && value.ValueKind == JsonValueKind.Number);
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint random = 0;
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 29, 1, 0), definitions, spells, ref random);
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), trace.GetProperty("itemValueOverride").GetUInt32());
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray());
        byte[] staged = session.Data.ToArray(); _ = PlayerAttributeEffects.Apply(staged, image, 1, -30, flags: 2);
        staged.AsSpan(0x4ce8, 0x34).CopyTo(session.Data[0x4ce8..]);
        var before = session.SnapshotBagComposition(); uint clockBefore = before.Clock, randomBefore = ItemStore.Read32(session.Data, 0x4eb2);
        int knowledgeOffset = 0x3d6c + (29 >> 3); byte knowledgeBefore = session.Data[knowledgeOffset];
        var used = UseComponentItem(session, handle); byte[] nativeAfter = Convert.FromHexString(trace.GetProperty("attributesAfterHex").GetString()!);
        string expectedMessage = trace.GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("text").GetString()!).Aggregate((left, right) => left + "\r\n" + right);
        string expectedName = TableItemNameRecovery.ReadBaseName(image, session.ItemRecords[duplicate], session.Data);
        if (random != 0 || !before.Bag.Single(entry => entry.Handle == handle).CanUse ||
            session.Data[0x4ce9] != nativeAfter[1] || session.Data[0x4cf1] != nativeAfter[9] ||
            session.Data[0x4cf5] != nativeAfter[13] || session.Data[0x4cf9] != nativeAfter[17] || session.Data[0x4ced] != nativeAfter[5] ||
            ItemStore.Word(session.Data, 0x4d00) != System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(nativeAfter.AsSpan(0x18)) ||
            ItemStore.Word(session.Data, 0x4d02) != System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(nativeAfter.AsSpan(0x1a)) ||
            used.Message != expectedMessage || used.Bag.Single(entry => entry.Handle == duplicate).Name != expectedName ||
            session.Data[knowledgeOffset] != (byte)(knowledgeBefore | (1 << (29 & 7))) ||
            used.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle) ||
            used.Clock - clockBefore != ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)) ||
            ItemStore.Read32(session.Data, 0x4eb2) != randomBefore)
            throw new InvalidDataException("Opening session Potion of Restore Attributes use differs from native effect, message, identification, time or consumption.");
        byte[] malformed = item.ToArray(); malformed[16]++;
        CheckSupportedPropertyVariant(image, malformed); ItemStore.Put(malformed,12,0x13fe); CheckSupportedPropertyVariant(image, malformed); ItemStore.Put(malformed,12,0x1069); CheckSupportedTargetVariant(image, malformed); ItemStore.Put(malformed,16,10);
        ushort malformedHandle = AttachItem(session, image, malformed);
        CheckIdentifyVariant(session, malformedHandle);
    }

    static void CheckMapScrollSession(NeImage image, byte[] definitions, byte[] spells, byte subtype)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint factoryRandom = 0;
        byte[] item = ConsumableItemFactoryRules.Create(new(64, subtype, 2, 0), definitions, spells, ref factoryRandom);
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
        int width = ItemStore.Word(session.Data, 0x482), height = ItemStore.Word(session.Data, 0x480);
        byte[] expectedMap = session.Data.Slice(0xce2, height * 64 * 3).ToArray();
        MapMappingRules.Reveal(expectedMap, width, height, new(before.X, before.Y), image.Data(image.Segments[20]), subtype == 38);
        int knowledgeOffset = 0x3d7c + (subtype >> 3); byte knowledge = session.Data[knowledgeOffset];
        uint randomBefore = ItemStore.Read32(session.Data, 0x4eb2), clockBefore = ItemStore.Read32(session.Data, 0x3cfa);
        var used = UseComponentItem(session, handle);
        if (factoryRandom != 0 || !before.Bag.Single(entry => entry.Handle == handle).CanUse ||
            before.Bag.Single(entry => entry.Handle == duplicate).Name != "A Scroll" ||
            used.Bag.Single(entry => entry.Handle == duplicate).Name != TableItemNameRecovery.ReadBaseName(image, session.ItemRecords[duplicate], session.Data) ||
            session.Data[knowledgeOffset] != (byte)(knowledge | (1 << (subtype & 7))) ||
            !session.Data.Slice(0xce2, expectedMap.Length).SequenceEqual(expectedMap) ||
            used.Message != OriginalTextRecovery.Read(image, 0x69).Replace("%i", OriginalTextRecovery.Read(image, 0x385), StringComparison.Ordinal) ||
            used.Clock - clockBefore != ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)) ||
            ItemStore.Read32(session.Data, 0x4eb2) != randomBefore || used.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle))
            throw new InvalidDataException($"Opening session Map {(subtype == 18 ? "Quadrant" : "Level")} scroll differs from native map reveal, identification, message, time or consumption.");

        var variantSession = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock());
        uint variantFactoryRandom = 0; byte[] variantItem = ConsumableItemFactoryRules.Create(new(64, subtype, 2, 0), definitions, spells, ref variantFactoryRandom);
        BinaryPrimitives.WriteUInt32LittleEndian(variantItem.AsSpan(2), 0x12345678);
        ushort variantHandle = AttachItem(variantSession, image, variantItem); var variantBefore = variantSession.SnapshotBagComposition();
        int variantHeight = ItemStore.Word(variantSession.Data, 0x480), variantWidth = ItemStore.Word(variantSession.Data, 0x482);
        byte[] variantMap = variantSession.Data.Slice(0xce2, variantHeight * 192).ToArray();
        MapMappingRules.Reveal(variantMap, variantWidth, variantHeight, new(variantBefore.X, variantBefore.Y), image.Data(image.Segments[20]), subtype == 38);
        int variantKnowledgeOffset = 0x3d7c + (subtype >> 3); byte variantKnowledge = variantSession.Data[variantKnowledgeOffset];
        uint variantClock = ItemStore.Read32(variantSession.Data, 0x3cfa), variantRandom = ItemStore.Read32(variantSession.Data, 0x4eb2);
        var variantUsed = UseComponentItem(variantSession, variantHandle);
        if (variantFactoryRandom != 0 || !variantBefore.Bag.Single(entry => entry.Handle == variantHandle).CanUse ||
            !variantSession.Data.Slice(0xce2, variantMap.Length).SequenceEqual(variantMap) ||
            variantSession.Data[variantKnowledgeOffset] != (byte)(variantKnowledge | (1 << (subtype & 7))) ||
            variantUsed.Message != OriginalTextRecovery.Read(image, 0x69).Replace("%i", OriginalTextRecovery.Read(image, 0x385), StringComparison.Ordinal) ||
            ItemStore.Read32(variantSession.Data, 0x4eb2) != variantRandom || variantUsed.Clock - variantClock != 100 ||
            variantUsed.Bag.Any(entry => entry.Handle == variantHandle) || variantSession.ItemRecords.ContainsKey(variantHandle))
            throw new InvalidDataException("Map scroll property variant did not reveal the map, identify and consume, and charge100 units.");

        byte[] malformed = item.ToArray(); malformed[16]++;
        CheckSupportedPropertyVariant(image, malformed);
    }

    static void CheckLevitationScrollSession(NeImage image, byte[] definitions, byte[] spells)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint random = 0;
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 11, 2, 0), definitions, spells, ref random);
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), 0x12345678);
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
        byte knowledge = session.Data[0x3d7d]; var start = ResistanceEffectRules.Change(11, 0, 1, 1, CombatDataRecovery.ReadResistanceMessages(image));
        var used = UseComponentItem(session, handle);
        if (random != 0 || !before.Bag.Single(entry => entry.Handle == handle).CanUse || before.Bag.Single(entry => entry.Handle == duplicate).Name != "A Scroll" ||
            used.Bag.Single(entry => entry.Handle == duplicate).Name != TableItemNameRecovery.ReadBaseName(image, session.ItemRecords[duplicate], session.Data) ||
            session.Data[0x3d7d] != (byte)(knowledge | 8) || ItemStore.Word(session.Data, 0x492e) != unchecked((ushort)start.Value) ||
            !session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString("0f003e00ffff00000000")) || ItemStore.Word(session.Data, 0x4ce6) != 0 ||
            used.Message != OriginalTextRecovery.Read(image, start.Notice.Message) || used.Clock - before.Clock != ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)) ||
            used.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle) || ItemStore.Read32(session.Data, 0x4eb2) != 0)
            throw new InvalidDataException("Opening session Levitation scroll differs from native effect, expiry, identification, time or consumption.");
    }

    static void CheckDetectMonstersScrollSession(NeImage image, byte[] definitions, byte[] spells, JsonElement root)
    {
        JsonElement trace = root.GetProperty("traces").EnumerateArray().Single(candidate => candidate.GetProperty("kind").GetByte() == 2 &&
            candidate.GetProperty("subtype").GetUInt16() == 8 && candidate.TryGetProperty("itemValueOverride", out var value) && value.ValueKind == JsonValueKind.Number);
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: trace.GetProperty("randomBefore").GetUInt32(), timeProvider: clock, animationTimeProvider: clock);
        uint factoryRandom = trace.GetProperty("factoryRandomBefore").GetUInt32();
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 8, 2, 0), definitions, spells, ref factoryRandom);
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), trace.GetProperty("itemValueOverride").GetUInt32());
        ushort handle = AttachItem(session, image, item); var before = session.SnapshotBagComposition();
        var used = UseComponentItem(session, handle);
        for (int frame = 0; used.Casting is not null && frame < 12; frame++)
        {
            clock.Advance(TimeSpan.FromSeconds(2));
            used = session.AdvanceCast(used.Casting.Id, used.Casting.Sequence);
        }
        JsonElement expiry = trace.GetProperty("monsterExpiry");
        if (factoryRandom != trace.GetProperty("factoryRandomAfter").GetUInt32() || !before.Bag.Single(entry => entry.Handle == handle).CanUse ||
            used.Casting is not null || ItemStore.Word(session.Data, 0x4942) != trace.GetProperty("detectMonstersCounterAfter").GetUInt16() ||
            !session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(expiry.GetProperty("currentBefore").GetString()!)) ||
            session.Data[0x3d7d] != trace.GetProperty("knowledgeAfter").GetByte() ||
            used.Message != trace.GetProperty("messages")[0].GetProperty("text").GetString() ||
            used.Clock - before.Clock != trace.GetProperty("clockAfter").GetUInt32() - trace.GetProperty("clockBefore").GetUInt32() ||
            used.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle) ||
            ItemStore.Read32(session.Data, 0x4eb2) != trace.GetProperty("randomAfter").GetUInt32())
            throw new InvalidDataException("Opening session Detect Monsters scroll value variant differs from native effect, expiry, message, identification, time or consumption.");
    }

    static void CheckPoisonScrollSession(NeImage image, byte[] definitions, byte[] spells)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); uint random = 0;
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 15, 2, 0), definitions, spells, ref random);
        item[9] = 0;
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray()); var before = session.SnapshotBagComposition();
        int knowledgeOffset = 0x3d7c + (15 >> 3); byte knowledge = session.Data[knowledgeOffset];
        uint expectedRandom = ItemStore.Word(session.Data, 0xb6) != 0 && session.Data[0x4eb6] == 1
            ? HealingItemAnimationRules.AdvanceRandom(0, OneBatchClock()) : 0;
        var used = UseComponentItem(session, handle);
        if (random != 0 || !before.Bag.Single(entry => entry.Handle == handle).CanUse || before.Bag.Single(entry => entry.Handle == duplicate).Name != "A Scroll" ||
            used.Bag.Single(entry => entry.Handle == duplicate).Name != TableItemNameRecovery.ReadBaseName(image, session.ItemRecords[duplicate], session.Data) ||
            session.Data[knowledgeOffset] != (byte)(knowledge | 0x80) || used.Message != OriginalTextRecovery.Read(image, 900) ||
            used.Clock - before.Clock != ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)) ||
            used.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle) || ItemStore.Read32(session.Data, 0x4eb2) != expectedRandom)
            throw new InvalidDataException("Opening session Neutralize Poison scroll differs from native effect, identification, time or consumption.");
    }

    static void CheckShieldScrollSession(NeImage image, byte[] definitions, byte[] spells)
    {
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x12345678, timeProvider: clock, animationTimeProvider: clock);
        uint factoryRandom = 0;
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 4, 2, 0), definitions, spells, ref factoryRandom);
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), 0x12345678);
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray());
        var before = session.SnapshotBagComposition(); byte knowledge = session.Data[0x3d7c]; uint randomBefore = ItemStore.Read32(session.Data, 0x4eb2);
        ushort actionCost = ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
        bool animates = ItemStore.Word(session.Data, 0xb6) != 0 && session.Data[0x4eb6] == 1;
        uint animatedRandom = randomBefore; SpellAnimationRules.Batch(false, 0, 0, ref animatedRandom);
        var started = UseComponentItem(session, handle);
        if (factoryRandom != 0 || !before.Bag.Single(entry => entry.Handle == handle).CanUse ||
            (started.Casting is { Phase: "animation", Sequence: 0, SpellIndex: 5 }) != animates ||
            animates && (started.Clock != before.Clock || session.Data[0x3d7c] != knowledge || !started.Bag.Any(entry => entry.Handle == handle) ||
                ItemStore.Read32(session.Data, 0x4eb2) != animatedRandom || ItemStore.Word(session.Data, 0x4d0e) != 0) ||
            !animates && (started.Clock - before.Clock != actionCost || ItemStore.Read32(session.Data, 0x4eb2) != randomBefore))
            throw new InvalidDataException("Shield scroll did not follow its native animation gate and defer/apply order.");
        var finished = started;
        if (animates)
        {
            clock.Advance(TimeSpan.FromSeconds(2));
            finished = session.AdvanceCast(started.Casting!.Id, started.Casting.Sequence);
        }
        if (finished.Casting is not null || finished.Message != "You feel protected!" || ItemStore.Word(session.Data, 0x4d0e) != 6 ||
            ItemStore.Word(session.Data, 0x4e1e) == 0 || ItemStore.Word(session.Data, 0x4e20) != 3 || ItemStore.Word(session.Data, 0x4e22) != 0xfffa ||
            session.Data[0x3d7c] != (byte)(knowledge | 0x10) || finished.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle) ||
            finished.Bag.Single(entry => entry.Handle == duplicate).Name == "A Scroll" ||
            finished.Clock - before.Clock != actionCost)
            throw new InvalidDataException("Shield scroll completion differs from its native effect, expiry, message, identification, consumption or time.");

        byte[] malformed = item.ToArray(); ItemStore.Put(malformed, 16, ushort.MaxValue);
        ushort malformedHandle = AttachItem(session, image, malformed); byte[] guardedData = session.Data.ToArray();
        var guardedRecords = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { UseComponentItem(session, malformedHandle); }
        catch (NotSupportedException error) when (error.Message == "This item-use effect is still being reconstructed.") { refused = true; }
        if (!refused || !guardedData.SequenceEqual(session.Data) || session.SnapshotBagComposition().Bag.Single(entry => entry.Handle == malformedHandle).CanUse ||
            session.ItemRecords.Count != guardedRecords.Count || guardedRecords.Any(pair => !session.ItemRecords.TryGetValue(pair.Key, out var raw) || !raw.SequenceEqual(pair.Value)))
            throw new InvalidDataException("A modified Shield scroll did not refuse before mutation.");
    }

    static void CheckSpellLearningScrollSession(NeImage image, byte[] definitions, byte[] spells)
    {
        uint random = 0x50f9;
        byte[] item = ConsumableItemFactoryRules.Create(new(64, 1, 2, 0), definitions, spells, ref random);
        const ushort spellIndex = 2;
        if (random != 0x55567c66 || BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(16)) != spellIndex)
            throw new InvalidDataException("Seeded spell-learning scroll factory record differs from native.");
        var session = new OpeningGameSession(image, [45, 45, 45, 45], startingSpell: 1, randomSeed: random, animationTimeProvider: new AdvancingAnimationClock());
        ushort handle = AttachItem(session, image, item), duplicate = AttachItem(session, image, item.ToArray());
        var before = session.SnapshotBagComposition(); byte knowledge = session.Data[0x3d7c];
        ushort actionCost = ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
        var learned = UseComponentItem(session, handle);
        string learnedName = learned.Bag.Single(entry => entry.Handle == duplicate).Name;
        string expectedName = TableItemNameRecovery.ReadBaseName(image, session.ItemRecords[duplicate], session.Data);
        string expectedMessage = ProgressionTextRecovery.Read(image, new(ExperienceCall.LearnMessage, StartingSpellRecovery.ReadChoices(image)[spellIndex].NameId));
        if (!before.Bag.Single(entry => entry.Handle == handle).CanUse ||
            learned.Message != expectedMessage ||
            session.Data[0x63e + spellIndex * 12] != 1 || ItemStore.Word(session.Data, 0x81c) != 1 || ItemStore.Word(session.Data, 0x81e) != spellIndex ||
            !learned.Spells.Any(spell => spell.Index == spellIndex && spell.CanCast) || session.Data[0x3d7c] != (byte)(knowledge | 2) ||
            learnedName != expectedName ||
            learned.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle) ||
            learned.Clock - before.Clock != actionCost || ItemStore.Read32(session.Data, 0x4eb2) != random)
            throw new InvalidDataException($"Opening session Scroll of Spell Learning differs from native: usable={before.Bag.Single(entry => entry.Handle == handle).CanUse}, message='{learned.Message}' expected '{expectedMessage}', name='{learnedName}' expected '{expectedName}', cost={session.Data[0x63e + spellIndex * 12]}, slots={ItemStore.Word(session.Data, 0x81c)}/{ItemStore.Word(session.Data, 0x81e)}, spell{spellIndex}={learned.Spells.Any(spell => spell.Index == spellIndex && spell.CanCast)}, knowledge={session.Data[0x3d7c]:x2}/{(byte)(knowledge | 2):x2}, clock={learned.Clock - before.Clock}/{actionCost}, itemPresent={learned.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle)}, rng={ItemStore.Read32(session.Data, 0x4eb2)}.");

        var knownSession = new OpeningGameSession(image, [45, 45, 45, 45], startingSpell: spellIndex, randomSeed: random, animationTimeProvider: new AdvancingAnimationClock());
        ushort knownHandle = AttachItem(knownSession, image, item); var knownBefore = knownSession.SnapshotBagComposition();
        byte[] knownTable = knownSession.Data.Slice(0x63a, 432).ToArray(), knownSlots = knownSession.Data.Slice(0x81c, 20).ToArray();
        var alreadyKnown = UseComponentItem(knownSession, knownHandle);
        if (alreadyKnown.Message != OriginalTextRecovery.Read(image, 0x209) ||
            !knownTable.SequenceEqual(knownSession.Data.Slice(0x63a, 432).ToArray()) ||
            !knownSlots.SequenceEqual(knownSession.Data.Slice(0x81c, 20).ToArray()) ||
            alreadyKnown.Clock - knownBefore.Clock != actionCost || alreadyKnown.Bag.Any(entry => entry.Handle == knownHandle) ||
            knownSession.ItemRecords.ContainsKey(knownHandle))
            throw new InvalidDataException("Already-learned Scroll of Spell Learning differs from the native refusal message and item/time costs.");

        byte[] malformed = item.ToArray(); malformed[6]++;
        var guardedSession = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock()); ushort malformedHandle = AttachItem(guardedSession, image, malformed);
        byte[] dataBefore = guardedSession.Data.ToArray(); var recordsBefore = guardedSession.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { UseComponentItem(guardedSession, malformedHandle); }
        catch (NotSupportedException error) when (error.Message.Contains("1078:0a94",StringComparison.Ordinal)) { refused = true; }
        bool nameRefused = false;
        try { guardedSession.SnapshotBagComposition(); }
        catch (NotSupportedException error) when (error.Message.Contains("1078:0a94",StringComparison.Ordinal)) { nameRefused = true; }
        if (!refused || !nameRefused ||
            !dataBefore.SequenceEqual(guardedSession.Data) || guardedSession.ItemRecords.Count != recordsBefore.Count ||
            recordsBefore.Any(pair => !guardedSession.ItemRecords.TryGetValue(pair.Key, out var raw) || !raw.SequenceEqual(pair.Value)))
            throw new InvalidDataException("Unresolved custom-name storage or unsupported spell-learning profile did not refuse before mutation.");
    }

    static void CheckDetectionSession(NeImage image, byte[] definitions, byte[] spells, byte kind, ushort subtype)
    {
        var clock = new OpeningCastingSelfTest.CastingClock(); var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x12345678, timeProvider: clock, animationTimeProvider: clock);
        uint randomBefore = ItemStore.Read32(session.Data, 0x4eb2); uint clockBefore = ItemStore.Read32(session.Data, 0x3cfa);
        uint random = 0; byte[] item = ConsumableItemFactoryRules.Create(new(64, subtype, kind, 0), definitions, spells, ref random);
        ushort handle = AttachItem(session, image, item); var before = session.SnapshotBagComposition();
        bool detectObjects = (kind, subtype) is (1, 5) or (2, 7), detectTraps = (kind, subtype) is (1, 8) or (2, 9), detectMonstersScroll = (kind, subtype) == (2, 8), detectMonsters = (kind, subtype) is (1, 4) or (2, 8);
        string detectMessage = detectMonsters ? OriginalTextRecovery.Read(image, CombatDataRecovery.ReadResistanceMessages(image)[3]) :
            OriginalTextRecovery.Read(image, detectTraps ? (ushort)0x37a : (ushort)0x379);
        int knowledgeOffset = (kind == 1 ? 0x3d6c : 0x3d7c) + (subtype >> 3); byte knowledgeBefore = session.Data[knowledgeOffset];
        int width = ItemStore.Word(session.Data, 0x482), height = ItemStore.Word(session.Data, 0x480);
        byte[] expectedMap = session.Data.Slice(0xce2, height * 64 * 3).ToArray(); uint expectedRandom = randomBefore;
        if (detectObjects)
        {
            ushort[] contents = new ushort[256];
            for (int index = 1; index < 256; index++)
            {
                ushort objectHandle = ItemStore.Word(session.Data, 0x4960 + index * 2);
                if (objectHandle != 0) contents[index] = ItemStore.Word(session.MapObject((byte)index), 2);
            }
            ObjectDetectionRules.Reveal(expectedMap, width, height, contents);
        }
        else if (detectTraps) expectedRandom = ObjectDetectionRules.RevealTraps(expectedMap, width, height, image.Data(image.Segments[20]),
            new(session.Data[0x4d1d], session.Data[0x4d1c]), expectedRandom);
        if (random != 0 || !before.Bag.Single(entry => entry.Handle == handle).CanUse) throw new InvalidDataException("Native detection item was not offered as usable.");
        var started = UseComponentItem(session, handle);
        if ((ItemStore.Word(item, 12) & 0x3ff) != 105)
        {
            // Original2096 is synchronous presentation-only. Direct callbacks now
            // finish through the native ordered item boundary; legacy105 detection uses its existing ring frames.
            if (started.Casting is not null || started.Message != detectMessage ||
                started.Clock - clockBefore != ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)) ||
                ItemStore.Read32(session.Data, 0x4eb2) != expectedRandom || session.Data[knowledgeOffset] != (byte)(knowledgeBefore | (1 << (subtype & 7))) ||
                started.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle) ||
                detectMonsters && (ItemStore.Word(session.Data, 0x4942) != 1 ||
                    !session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString("1e005d00ffff00000000"))) ||
                !session.Data.Slice(0xce2, expectedMap.Length).SequenceEqual(expectedMap))
                throw new InvalidDataException("Direct detection callback differs from native map, counter, timer, message, identification, RNG, time or consumption.");
            return;
        }
        if (started.Casting is not { SpellIndex: 1 or 9, Phase: "animation", Sequence: 0 } || started.Clock != clockBefore ||
            ItemStore.Read32(session.Data, 0x4eb2) != randomBefore || session.Data[knowledgeOffset] != knowledgeBefore ||
            started.Bag.All(entry => entry.Handle != handle))
            throw new InvalidDataException("Detection item did not wait for its native ring before applying effects.");
        byte[] guarded = session.Data.ToArray(); bool blocked = false;
        try { session.Move(1); } catch (NotSupportedException error) when (error.Message == "Finish casting before continuing.") { blocked = true; }
        if (!blocked || !session.Data.SequenceEqual(guarded)) throw new InvalidDataException("Detection item animation allowed another game action.");
        for (int sequence = 0; sequence < 12; sequence++)
        {
            var frame = session.SnapshotBagComposition().Casting!;
            if (frame.Sequence != sequence) throw new InvalidDataException("Detection item skipped a ring frame.");
            clock.Advance(TimeSpan.FromMilliseconds(140)); var next = session.AdvanceCast(frame.Id, frame.Sequence);
            if (sequence < 11 && next.Casting?.Sequence != sequence + 1) throw new InvalidDataException("Detection item animation ended early.");
            if (sequence == 11 && (next.Casting is not null || next.Message != detectMessage ||
                next.Clock - clockBefore != ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)) ||
                ItemStore.Read32(session.Data, 0x4eb2) != expectedRandom || session.Data[knowledgeOffset] != (byte)(knowledgeBefore | (1 << (subtype & 7))) ||
                next.Bag.Any(entry => entry.Handle == handle) || session.ItemRecords.ContainsKey(handle) ||
                detectMonsters && (ItemStore.Word(session.Data, 0x4942) != 1 ||
                    !session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(detectMonstersScroll ? "0f005d00ffff00000000" : "1e005d00ffff00000000"))) ||
                !session.Data.Slice(0xce2, expectedMap.Length).SequenceEqual(expectedMap)))
                throw new InvalidDataException("Detection item completion differs from native effect, identification, time or consumption.");
        }
        var retry = session.AdvanceCast(started.Casting!.Id, 11);
        if (retry.Message != detectMessage || ItemStore.Read32(session.Data, 0x4eb2) != expectedRandom)
            throw new InvalidDataException("Detection item final-frame retry did not preserve its result.");
    }

    static void CheckTrapDetectionWorld(NeImage image)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); var levels = new LevelWorld(world, items, image);
        byte[] data = world.Player.Data; int width = ItemStore.Word(data, 0x482), height = ItemStore.Word(data, 0x480);
        int playerX = data[0x4d1d], playerY = data[0x4d1c];
        int near = (playerY * 64 + playerX + 10) * 3, far = (playerY * 64 + playerX + 11) * 3;
        data[near] = 34; data[near + 1] = 0x10; data[far] = 61; data[far + 1] = 0x10;
        const uint randomBefore = 1867; ItemStore.Put32(data, 0x4eb2, randomBefore);
        byte[] expectedMap = data.AsSpan(0xce2, height * 64 * 3).ToArray();
        uint expectedRandom = ObjectDetectionRules.RevealTraps(expectedMap, width, height, image.Data(image.Segments[20]), new((short)playerX, (short)playerY), randomBefore);
        levels.RevealTraps();
        if (!data.AsSpan(0xce2, expectedMap.Length).SequenceEqual(expectedMap) || ItemStore.Read32(data, 0x4eb2) != expectedRandom)
            throw new InvalidDataException("LevelWorld did not publish the native trap reveal map and RNG.");
    }

    static void CheckTimedList(NeImage image, JsonElement trace, string prefix, ushort pointer)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); byte[] data = world.Player.Data;
        string? beforeHex = trace.GetProperty(prefix + "BeforeHex").GetString(); ushort nativeBefore = trace.GetProperty(prefix + "HandleBefore").GetUInt16();
        ushort handle = 0;
        if (beforeHex is not null)
        {
            handle = items.Allocate(Convert.FromHexString(beforeHex)); ItemStore.Put(data, pointer, handle);
        }
        if ((nativeBefore == 0) != (beforeHex is null)) throw new InvalidDataException($"Native {prefix} timed list handle/record presence disagrees.");
        TimedDamageQueue.RemoveType(data, items, pointer, TimedDamageQueue.Damage32);
        ushort afterHandle = ItemStore.Word(data, pointer), nativeAfter = trace.GetProperty(prefix + "HandleAfter").GetUInt16();
        string? afterHex = trace.GetProperty(prefix + "AfterHex").GetString(); bool nativeFreed = trace.GetProperty(prefix + "Freed").GetBoolean();
        bool managedFreed = handle != 0 && afterHandle == 0 && !items.Records.ContainsKey(handle);
        if ((nativeAfter == 0) != (afterHex is null) || (afterHandle == 0) != (afterHex is null) || nativeFreed != managedFreed ||
            afterHex is not null && !items.Record(afterHandle).SequenceEqual(Convert.FromHexString(afterHex)))
            throw new InvalidDataException($"Cure-potion {prefix} timed-list removal differs from native bytes, pointer or release.");
    }

    static ushort AttachItem(OpeningGameSession session, NeImage image, byte[] item)
    {
        var records = (Dictionary<ushort, byte[]>)session.ItemRecords;
        ushort player = ItemStore.Word(session.Data, 0x4dea), bagHandle = ItemStore.Word(records[player], 43 + 13 * 5);
        byte[] bag = records[bagHandle]; ushort count = ItemStore.Word(bag, 36), capacity = ItemStore.Word(bag, 38);
        if (count == capacity) { capacity = (ushort)(count + 2); Array.Resize(ref bag, 40 + capacity * 5); ItemStore.Put(bag, 38, capacity); records[bagHandle] = bag; }
        ushort handle = 0xfffe; while (records.ContainsKey(handle)) handle -= 2;
        records.Add(handle, item); ItemStore.Put(bag, 43 + count * 5, handle); ItemStore.Put(bag, 36, (ushort)(count + 1));
        var contribution = ItemContributionRules.Read(item, ItemDataRecovery.ReadContributionSegment(image));
        for (ushort container = bagHandle; container != 0; container = ItemStore.Word(records[container], 10))
        {
            ItemStore.Put32(records[container], 12, unchecked(ItemStore.Read32(records[container], 12) + contribution.Weight));
            ItemStore.Put32(records[container], 16, unchecked(ItemStore.Read32(records[container], 16) + contribution.Word10));
        }
        return handle;
    }

    static void CheckHrungnirAmuletValueVariant(NeImage image, byte[] definitions)
    {
        uint random = 0;
        byte[] amulet = EffectItemFactoryRules.Create(new(6, 10, 5, 8), definitions, ref random);
        BinaryPrimitives.WriteUInt32LittleEndian(amulet.AsSpan(2), 0x12345678);
        var session = new OpeningGameSession(image, [45, 45, 45, 45], animationTimeProvider: new AdvancingAnimationClock());
        ushort handle = AttachItem(session, image, amulet);
        if (!session.SnapshotBagComposition().Bag.Single(item => item.Handle == handle).CanUse || UseComponentItem(session, handle).Story is not { Id: 12 })
            throw new InvalidDataException("A valid Hrungnir amulet was not admitted and used from its effect properties when only its stored value changed.");
    }

    static bool IsType102PotionRecord(ReadOnlySpan<byte> item) => item.Length == 42 && item[0] == 1 && item[1] == 3 &&
        item[8] == 0x54 && (item[9] & ~2) == 0 && item[10] == 0x32 && item[11] == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x9066 && BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0x78 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 0xffff && item[18..22].IndexOfAnyExcept((byte)0) < 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[22..]) == 0x1066 && BinaryPrimitives.ReadUInt16LittleEndian(item[24..]) == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[26..]) == 1 && item[28..].IndexOfAnyExcept((byte)0) < 0;
    static bool IsTrueSightPotionRecord(ReadOnlySpan<byte> item) => item.Length == 42 && item[0] == 1 && item[1] == 9 &&
        item[8] == 0x54 && (item[9] & ~2) == 0 && item[10] == 0x32 && item[11] == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x9049 && BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0x78 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 0xffff && item[18..22].IndexOfAnyExcept((byte)0) < 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[22..]) == 0x1049 && BinaryPrimitives.ReadUInt16LittleEndian(item[24..]) == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[26..]) == 1 &&
        item[28..].IndexOfAnyExcept((byte)0) < 0;
    static bool IsPhaseDoorScroll(ReadOnlySpan<byte> item) => item.Length == 22 && item[0] == 2 && item[1] == 6 &&
        item[8] == 0x54 && (item[9] & ~2) == 0 && item[10] == 0x11 && item[11] == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x1069 && BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 4 && BinaryPrimitives.ReadUInt32LittleEndian(item[18..]) == 0;

    static bool IsBanishingFearPotion(ReadOnlySpan<byte> item) => item.Length == 22 && item[0] == 1 && item[1] == 7 &&
        (item[8] & 0x14) == 0x14 && (item[8] & 0xc0) == 0x40 && item[10] == 0x11 && item[11] == 0 &&
        System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x1065 &&
        System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0 &&
        System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 1 &&
        System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(item[18..]) == 0 &&
        System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(item[20..]) == 0;
    static bool MatchesExceptKnowledgeBit(ReadOnlySpan<byte> item, ReadOnlySpan<byte> expected)
    {
        if (item.Length != expected.Length || ((item[9] ^ expected[9]) & ~2) != 0) return false;
        for (int index = 0; index < item.Length; index++)
            if (index != 9 && item[index] != expected[index]) return false;
        return true;
    }
    static bool IsLevitationPotion(ReadOnlySpan<byte> item) => item.Length == 42 && item[0] == 1 && item[1] == 1 &&
        item[8] == 0x54 && (item[9] & ~2) == 0 && item[10] == 0x32 && item[11] == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x903e && BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0x78 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 0xffff && item[18..22].IndexOfAnyExcept((byte)0) < 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[22..]) == 0x103e && BinaryPrimitives.ReadUInt16LittleEndian(item[24..]) == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[26..]) == 1 && item[28..].IndexOfAnyExcept((byte)0) < 0;
    static bool IsLevitationScroll(ReadOnlySpan<byte> item) => item.Length == 22 && item[0] == 2 && item[1] == 11 &&
        item[8] == 0x54 && (item[9] & ~2) == 0 && item[10] == 0x11 && item[11] == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x1069 && BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 11 && BinaryPrimitives.ReadUInt32LittleEndian(item[18..]) == 0;
    static bool IsRuneOfReturnScroll(ReadOnlySpan<byte> item) => MatchesExceptKnowledgeBit(item, Convert.FromHexString("020ab00400000000540211007e100000000000000000"));
}
