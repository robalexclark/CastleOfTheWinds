using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ChargedItemUseSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/charged-item-use-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(input);
        var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256) throw new InvalidDataException("Charged item fixture source mismatch.");
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(games[0]);
        int count = 0, expectedUses = root.GetProperty("traces").EnumerateArray().Sum(trace => trace.GetProperty("uses").GetArrayLength());
        foreach (var trace in root.GetProperty("traces").EnumerateArray())
        {
            var clock = new OpeningCastingSelfTest.CastingClock();
            var session = new OpeningGameSession(games[0], [45, 45, 45, 45], timeProvider: clock);
            byte kind = trace.GetProperty("kind").GetByte(); ushort subtype = trace.GetProperty("subtype").GetUInt16();
            int knowledgeOffset = trace.GetProperty("knowledgeOffset").GetInt32();
            int[]? detectionContents = trace.GetProperty("detectionContents").ValueKind == JsonValueKind.Null ? null :
                trace.GetProperty("detectionContents").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            var uses = trace.GetProperty("uses").EnumerateArray().ToArray();
            ushort handle = AttachItem(session, games[0], Convert.FromHexString(uses[0].GetProperty("itemBeforeHex").GetString()!));
            foreach (var use in uses)
            {
                byte[] expectedBefore = Convert.FromHexString(use.GetProperty("itemBeforeHex").GetString()!);
                if (!session.ItemRecords[handle].SequenceEqual(expectedBefore))
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} did not retain its native record before use.");
                ItemStore.Put(session.Data, 0x4cfc, use.GetProperty("healthBefore").GetUInt16());
                ItemStore.Put(session.Data, 0x4cfe, use.GetProperty("maximumHealth").GetUInt16());
                ItemStore.Put32(session.Data, 0x4eb2, use.GetProperty("randomBefore").GetUInt32());
                string? detectionBefore = use.GetProperty("detectionBeforeHex").GetString();
                if (detectionBefore is not null)
                {
                    Convert.FromHexString(detectionBefore).CopyTo(session.Data[0xce2..]);
                    if (detectionContents is not null)
                        for (int index = 1; index < 256; index++)
                        {
                            if (detectionContents[index] == 0) continue;
                            if (!session.MapObject((byte)index).IsEmpty)
                                ItemStore.Put(session.MapObject((byte)index), 2, (ushort)detectionContents[index]);
                        }
                }
                var before = session.SnapshotBagComposition();
                if (!before.Bag.Single(entry => entry.Handle == handle).CanUse)
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} was not offered as usable.");
                byte knowledgeBefore = session.Data[knowledgeOffset];
                uint clockBefore = before.Clock;
                bool detection = use.GetProperty("animationCalls").GetArrayLength() != 0;
                // Capture pins B6=0; test ring UI separately, keeping the original point-animation setting.
                ItemStore.Put(session.Data, 0xb6, detection ? (ushort)1 : (ushort)0);
                OpeningSnapshot result;
                if (detection)
                {
                    var started = session.UseBagComposition(handle); OpeningSnapshot final = started;
                    int producer = BinaryPrimitives.ReadUInt16LittleEndian(definitions.AsSpan((kind == 3 ? 0x22d1 : 0x1f77) + subtype * 14 + 2));
                    int animationSpell = producer == 9 ? 9 : 1;
                    // Native1522/2c00 debits before2096;1956 knowledge and action time follow it.
                    byte[] debited = Convert.FromHexString(use.GetProperty("itemAfterHex").GetString()!);
                    if (started.Casting is not { Phase: "animation", Sequence: 0 } initialFrame || initialFrame.SpellIndex != animationSpell || started.Clock != clockBefore ||
                        !session.ItemRecords[handle].SequenceEqual(debited) || session.Data[knowledgeOffset] != knowledgeBefore || ItemStore.Word(session.Data, 0x4c28) != handle)
                        throw new InvalidDataException($"Charged detection kind{kind} subtype{subtype} did not retain its native pre-animation debit.");
                    for (int sequence = 0; sequence < 12; sequence++)
                    {
                        var frame = session.SnapshotBagComposition().Casting!;
                        if (frame.Sequence != sequence) throw new InvalidDataException("Charged detection skipped a ring frame.");
                        clock.Advance(TimeSpan.FromMilliseconds(140));
                        final = session.AdvanceCast(frame.Id, frame.Sequence);
                        if (sequence < 11 && final.Casting?.Sequence != sequence + 1)
                            throw new InvalidDataException("Charged detection ended its ring early.");
                    }
                    result = final;
                }
                else result = session.UseBagComposition(handle);
                string? itemAfter = use.GetProperty("itemAfterHex").GetString();
                if (itemAfter is null ? session.ItemRecords.ContainsKey(handle) : !session.ItemRecords[handle].SequenceEqual(Convert.FromHexString(itemAfter)))
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} record differs from native after use.");
                if (!result.Bag.Any(entry => entry.Handle == handle))
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} disappeared from the bag.");
                string expectedMessage = use.GetProperty("messages")[0].GetProperty("text").GetString()!;
                if (result.Message != expectedMessage)
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} message '{result.Message}' differs from native '{expectedMessage}'.");
                if (unchecked(result.Clock - clockBefore) != unchecked(use.GetProperty("clockAfter").GetUInt32() - use.GetProperty("clockBefore").GetUInt32()))
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} action time differs from native.");
                if (ItemStore.Read32(session.Data, 0x4eb2) != use.GetProperty("randomAfter").GetUInt32())
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} RNG differs from native.");
                if (session.Data[knowledgeOffset] != use.GetProperty("knowledgeAfter").GetByte())
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} identification differs from native.");
                if (result.Health != use.GetProperty("healthAfter").GetInt16())
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} health differs from native.");
                string? detectionAfter = use.GetProperty("detectionAfterHex").GetString();
                if (detectionAfter is not null && !session.Data.Slice(0xce2, 0x3000).SequenceEqual(Convert.FromHexString(detectionAfter)))
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} map effect differs from native.");
                if (use.GetProperty("detectMonstersCounter").GetUInt16() != 0 &&
                    (ItemStore.Word(session.Data, 0x4942) != use.GetProperty("detectMonstersCounter").GetUInt16() ||
                     !session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(use.GetProperty("detectMonstersCurrent").GetString()!)) ||
                     ItemStore.Word(session.Data, 0x4ce6) != use.GetProperty("detectMonstersQueue").GetUInt16()))
                    throw new InvalidDataException($"Charged item kind{kind} subtype{subtype} monster timer differs from native.");
                count++;
            }
        }
        if (count != expectedUses || expectedUses != 22) throw new InvalidDataException("Charged item use fixture cases missing.");
        CheckChargedMagicArrowTarget(games[0], definitions);
        CheckChargedLightTarget(games[0]);
        CheckChargedProjectileTarget(games[0], "charged-cold-bolt-wand-episode-1.json.gz",
            "17409284726393f7bee42cc5e2287d20c36b36d7bedff9a9fb23fc06a770743c", "9f28661edaf80226276a41ce56818a572182226025634cf0dad90c47b97cfb7b", 9, 7, "Cold Bolt");
        CheckChargedProjectileTarget(games[0], "charged-fire-bolt-wand-episode-1.json.gz",
            "13450bce6d3fafa3f2984ef39f9b96ad269097cdb7df29962b744ddc2c8918fb", "3a0a67fe0839a2561fb2d52de07031ba8f3c126836bf4ea684fb81dbad924812", 14, 15, "Fire Bolt");
        CheckChargedProjectileTarget(games[0], "charged-lightning-bolt-wand-episode-1.json.gz",
            "0521cffd4204a219594f063b7ac471d52b7ce3759fbce79a570d15c611196d74", "2bfa42e9385834b41b40530a05f776a8a6f37e33eafd6a22e27935682d00b651", 10, 16, "Lightning Bolt");
        CheckUnsupportedChargedItems(games[0], definitions);
        CheckChargedSaveReload(games[0], definitions);
        CheckCompoundChargedSave(games[0], definitions);
        CheckLateRefusalRetry(games[0], definitions);
        Console.WriteLine($"PASS explicit bag-component charged item use: {count} native uses cover empty wands, Detect Objects/Monsters/Traps, 40/60/100% healing, one- and two-charge wand/staff records, per-charge price reduction, kind3/4 knowledge bytes, zero-charge dead-wand mutation, elapsed time and detection RNG/maps.");
    }

    static void CheckChargedMagicArrowTarget(NeImage image, byte[] definitions)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/charged-magic-arrow-wand-episode-1.json.gz"));
        byte[] fixture = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(fixture)) != "179771f9d8bfb27cf2d5a3bee994b6e9bd887ded3f34952179710ba6258fa3ce")
            throw new InvalidDataException("Charged Magic Arrow fixture bytes changed.");
        using var file = new MemoryStream(fixture); using var input = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument oracle = JsonDocument.Parse(input);
        JsonElement use = oracle.RootElement.GetProperty("traces")[0].GetProperty("uses")[0];
        if (oracle.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            oracle.RootElement.GetProperty("resultSha256").GetString() != "65d64da056e03385df203222d5a011feafd0b89339cf1e135d62f6c53c96e7c0" ||
            oracle.RootElement.GetProperty("traces")[0].GetProperty("kind").GetByte() != 3 ||
            oracle.RootElement.GetProperty("traces")[0].GetProperty("subtype").GetUInt16() != 2)
            throw new InvalidDataException("Charged Magic Arrow fixture identity changed.");
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: clock);
        ItemStore.Put(session.Data, 0x412c, 48 * 32); ItemStore.Put(session.Data, 0x412e, 40 * 32);
        ushort handle = AttachItem(session, image, Convert.FromHexString(use.GetProperty("itemBeforeHex").GetString()!));
        ushort mana = ItemStore.Word(session.Data, 0x4d00); uint random = ItemStore.Read32(session.Data, 0x4eb2);
        uint initialClock = ItemStore.Read32(session.Data, 0x3cfa);
        OpeningSnapshot pending = session.UseBagComposition(handle);
        CastingView target = pending.Casting ?? throw new InvalidDataException("Charged Magic Arrow did not open target selection.");
        JsonElement nativePending = use.GetProperty("pendingState"); byte[] nativePendingData = Convert.FromHexString(nativePending.GetProperty("data").GetString()!);
        if (target.Phase != "target" || target.SpellIndex != 3 || pending.Message != "Command Pending: Magic Spell..." ||
            !session.ItemRecords[handle].SequenceEqual(Convert.FromHexString(use.GetProperty("itemAfterHex").GetString()!)) ||
            session.Data[0x4100] != nativePendingData[0x4100] || ItemStore.Word(session.Data, 0x98) != 6 ||
            ItemStore.Word(session.Data, 0x830) != 3 || ItemStore.Word(session.Data, 0x32a) != 0x29 ||
            ItemStore.Word(session.Data, 0x32e) != use.GetProperty("deferredTime").GetUInt16() ||
            session.Data[0x4eb6] != nativePendingData[0x4eb6] || ItemStore.Word(session.Data, 0x4d00) != mana ||
            ItemStore.Word(session.Data, 0x4d00) != ItemStore.Word(nativePendingData, 0x4d00) ||
            ItemStore.Read32(session.Data, 0x4eb2) != random ||
            ItemStore.Read32(session.Data, 0x3cfa) != ItemStore.Read32(nativePendingData, 0x3cfa))
            throw new InvalidDataException("Charged Magic Arrow did not match native pending selection, charge, mana, RNG and deferred-time state.");
        JsonElement nativeTarget = use.GetProperty("target");
        int x = nativeTarget.GetProperty("targetPosition")[0].GetInt32();
        int y = nativeTarget.GetProperty("targetPosition")[1].GetInt32();
        if (session.Data[0x4d1d] != x || session.Data[0x4d1c] != y)
            throw new InvalidDataException("Charged Magic Arrow target coordinates differ from the native trace.");
        OpeningSnapshot completed = session.TargetSpell(target.Id, x, y);
        string nativeMessage = nativeTarget.GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("text").GetString())
            .Last(message => message != "Command Pending: Magic Spell...")!;
        if (completed.Message != nativeMessage || session.Data[0x98] != 0 || ItemStore.Word(session.Data, 0x830) != 0xffff ||
            ItemStore.Word(session.Data, 0x32a) != 0 || ItemStore.Word(session.Data, 0x4d00) != mana ||
            ItemStore.Read32(session.Data, 0x4eb2) != random || unchecked(ItemStore.Read32(session.Data, 0x3cfa) - initialClock) != 100 ||
            !session.ItemRecords[handle].SequenceEqual(Convert.FromHexString(use.GetProperty("itemAfterHex").GetString()!)))
            throw new InvalidDataException("Charged Magic Arrow target completion differs from the native effect or deferred item cost.");

        var canceledSession = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock());
        ItemStore.Put(canceledSession.Data, 0x412c, 48 * 32); ItemStore.Put(canceledSession.Data, 0x412e, 40 * 32);
        ushort canceledHandle = AttachItem(canceledSession, image, Convert.FromHexString(use.GetProperty("itemBeforeHex").GetString()!));
        CastingView canceledTarget = canceledSession.UseBagComposition(canceledHandle).Casting!;
        OpeningSnapshot canceled = canceledSession.CancelTarget(canceledTarget.Id);
        if (canceled.Message != "Command Aborted." || canceledSession.Data[0x98] != 0 ||
            ItemStore.Word(canceledSession.Data, 0x830) != 0xffff || ItemStore.Word(canceledSession.Data, 0x32a) != 0 ||
            ItemStore.Word(canceledSession.Data, 0x32e) != 100 ||
            !canceledSession.ItemRecords[canceledHandle].SequenceEqual(Convert.FromHexString(use.GetProperty("itemAfterHex").GetString()!)))
            throw new InvalidDataException("Charged Magic Arrow cancellation refunded the charge or diverged from native target state.");
        Console.WriteLine("PASS charged Magic Arrow wand: native charge/knowledge mutation, mana-free deferred target time, projectile completion and cancellation.");
    }

    static void CheckChargedLightTarget(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/charged-light-wand-episode-1.json.gz"));
        byte[] fixture = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(fixture)) != "2a255b5dee8a5ebb1b5081fe6fe4790bdbff5c6209edf7625f2ae79d606c41ee")
            throw new InvalidDataException("Charged Light wand fixture bytes changed.");
        using var file = new MemoryStream(fixture); using var input = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument oracle = JsonDocument.Parse(input);
        JsonElement root = oracle.RootElement, use = root.GetProperty("traces")[0].GetProperty("uses")[0];
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() != "f5f780185b24bb1054fcbfcca043263f5e7cb782e079bda3811956ad3dad3ac5" ||
            root.GetProperty("traces")[0].GetProperty("kind").GetByte() != 3 ||
            root.GetProperty("traces")[0].GetProperty("subtype").GetUInt16() != 1)
            throw new InvalidDataException("Charged Light wand fixture identity changed.");
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock());
        ItemStore.Put(session.Data, 0x412c, 48 * 32); ItemStore.Put(session.Data, 0x412e, 40 * 32);
        ushort handle = AttachItem(session, image, Convert.FromHexString(use.GetProperty("itemBeforeHex").GetString()!));
        ushort mana = ItemStore.Word(session.Data, 0x4d00); uint random = ItemStore.Read32(session.Data, 0x4eb2);
        uint initialClock = ItemStore.Read32(session.Data, 0x3cfa);
        OpeningSnapshot pending = session.UseBagComposition(handle);
        CastingView target = pending.Casting ?? throw new InvalidDataException("Charged Light wand did not open target selection.");
        JsonElement nativePending = use.GetProperty("pendingState"); byte[] nativePendingData = Convert.FromHexString(nativePending.GetProperty("data").GetString()!);
        if (target.Phase != "target" || target.SpellIndex != 2 || pending.Message != "Command Pending: Magic Spell..." ||
            !session.ItemRecords[handle].SequenceEqual(Convert.FromHexString(use.GetProperty("itemAfterHex").GetString()!)) ||
            session.Data[0x4100] != nativePendingData[0x4100] || ItemStore.Word(session.Data, 0x98) != 6 ||
            ItemStore.Word(session.Data, 0x830) != 2 || ItemStore.Word(session.Data, 0x32a) != 0x29 ||
            ItemStore.Word(session.Data, 0x32e) != use.GetProperty("deferredTime").GetUInt16() ||
            ItemStore.Word(session.Data, 0x4d00) != mana || ItemStore.Read32(session.Data, 0x4eb2) != random ||
            ItemStore.Read32(session.Data, 0x3cfa) != ItemStore.Read32(nativePendingData, 0x3cfa))
            throw new InvalidDataException("Charged Light wand pending state differs from native charge, knowledge, mana, RNG or deferred-time state.");
        JsonElement nativeTarget = use.GetProperty("target");
        int x = nativeTarget.GetProperty("targetPosition")[0].GetInt32(); int y = nativeTarget.GetProperty("targetPosition")[1].GetInt32();
        if (session.Data[0x4d1d] != 13 || session.Data[0x4d1c] != 17 || x != 15 || y != 17)
            throw new InvalidDataException("Charged Light wand target coordinates differ from the native trace.");
        OpeningSnapshot completed = session.TargetSpell(target.Id, x, y);
        byte[] nativeTargetData = Convert.FromHexString(nativeTarget.GetProperty("data").GetString()!);
        if (completed.Message.Length != 0 || !session.Data.Slice(0xce2, 0x3000).SequenceEqual(nativeTargetData.AsSpan(0xce2, 0x3000)) ||
            ItemStore.Word(session.Data, 0x98) != 0 || ItemStore.Word(session.Data, 0x830) != 0xffff ||
            ItemStore.Word(session.Data, 0x32a) != 0 || ItemStore.Word(session.Data, 0x4d00) != mana ||
            ItemStore.Read32(session.Data, 0x4eb2) != random || unchecked(ItemStore.Read32(session.Data, 0x3cfa) - initialClock) != 100)
            throw new InvalidDataException("Charged Light target completion differs from the native map effect, resources or deferred action time.");

        var canceled = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock());
        ItemStore.Put(canceled.Data, 0x412c, 48 * 32); ItemStore.Put(canceled.Data, 0x412e, 40 * 32);
        ushort canceledHandle = AttachItem(canceled, image, Convert.FromHexString(use.GetProperty("itemBeforeHex").GetString()!));
        CastingView canceledTarget = canceled.UseBagComposition(canceledHandle).Casting!;
        OpeningSnapshot cancel = canceled.CancelTarget(canceledTarget.Id);
        if (cancel.Message != "Command Aborted." || canceled.Data[0x98] != 0 ||
            ItemStore.Word(canceled.Data, 0x830) != 0xffff || ItemStore.Word(canceled.Data, 0x32a) != 0 ||
            ItemStore.Word(canceled.Data, 0x32e) != 100 || ItemStore.Read32(canceled.Data, 0x3cfa) != initialClock ||
            !canceled.ItemRecords[canceledHandle].SequenceEqual(Convert.FromHexString(use.GetProperty("itemAfterHex").GetString()!)))
            throw new InvalidDataException("Charged Light cancellation refunded the charge or advanced time.");
        Console.WriteLine("PASS charged Light wand: native charge/knowledge mutation, mana-free target, deferred time and cancellation.");
    }

    static void CheckChargedProjectileTarget(NeImage image, string fixtureName, string fixtureHash, string resultHash,
        ushort subtype, ushort spellIndex, string spellName)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", fixtureName));
        byte[] fixture = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(fixture)) != fixtureHash)
            throw new InvalidDataException($"Charged {spellName} wand fixture bytes changed.");
        using var file = new MemoryStream(fixture); using var input = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument oracle = JsonDocument.Parse(input);
        JsonElement root = oracle.RootElement, use = root.GetProperty("traces")[0].GetProperty("uses")[0];
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() != resultHash ||
            root.GetProperty("traces")[0].GetProperty("kind").GetByte() != 3 ||
            root.GetProperty("traces")[0].GetProperty("subtype").GetUInt16() != subtype)
            throw new InvalidDataException($"Charged {spellName} wand fixture identity changed.");
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock());
        byte[] nativeBefore = Convert.FromHexString(use.GetProperty("preUseData").GetString()!);
        ItemStore.Put(session.Data, 0xb6, ItemStore.Word(nativeBefore, 0xb6));
        ItemStore.Put(session.Data, 0x412c, 48 * 32); ItemStore.Put(session.Data, 0x412e, 40 * 32);
        ushort handle = AttachItem(session, image, Convert.FromHexString(use.GetProperty("itemBeforeHex").GetString()!));
        ushort mana = ItemStore.Word(session.Data, 0x4d00); uint random = ItemStore.Read32(session.Data, 0x4eb2);
        uint initialClock = ItemStore.Read32(session.Data, 0x3cfa);
        OpeningSnapshot pending = session.UseBagComposition(handle);
        CastingView target = pending.Casting ?? throw new InvalidDataException($"Charged {spellName} wand did not open target selection.");
        JsonElement nativePending = use.GetProperty("pendingState"); byte[] nativePendingData = Convert.FromHexString(nativePending.GetProperty("data").GetString()!);
        if (target.Phase != "target" || target.SpellIndex != spellIndex || pending.Message != "Command Pending: Magic Spell..." ||
            !session.ItemRecords[handle].SequenceEqual(Convert.FromHexString(use.GetProperty("itemAfterHex").GetString()!)) ||
            session.Data[0x4100] != nativePendingData[0x4100] || ItemStore.Word(session.Data, 0x98) != 6 ||
            ItemStore.Word(session.Data, 0x830) != spellIndex || ItemStore.Word(session.Data, 0x32a) != 0x29 ||
            ItemStore.Word(session.Data, 0x32e) != use.GetProperty("deferredTime").GetUInt16() ||
            ItemStore.Word(session.Data, 0x4d00) != mana || ItemStore.Read32(session.Data, 0x4eb2) != random ||
            ItemStore.Read32(session.Data, 0x3cfa) != ItemStore.Read32(nativePendingData, 0x3cfa))
            throw new InvalidDataException($"Charged {spellName} pending state differs from native charge, knowledge, mana, RNG or deferred-time state.");
        JsonElement nativeTarget = use.GetProperty("target");
        int x = nativeTarget.GetProperty("targetPosition")[0].GetInt32(); int y = nativeTarget.GetProperty("targetPosition")[1].GetInt32();
        if (session.Data[0x4d1d] != 13 || session.Data[0x4d1c] != 17 || x != 15 || y != 17)
            throw new InvalidDataException($"Charged {spellName} target coordinates differ from the native trace.");
        OpeningSnapshot completed = session.TargetSpell(target.Id, x, y);
        string nativeMessage = nativeTarget.GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("text").GetString())
            .Last(message => message != "Command Pending: Magic Spell...")!;
        byte[] nativeTargetData = Convert.FromHexString(nativeTarget.GetProperty("data").GetString()!);
        if (completed.Message != nativeMessage || !session.Data.Slice(0xce2, 0x3000).SequenceEqual(nativeTargetData.AsSpan(0xce2, 0x3000)) ||
            ItemStore.Word(session.Data, 0x98) != 0 || ItemStore.Word(session.Data, 0x830) != 0xffff ||
            ItemStore.Word(session.Data, 0x32a) != 0 || ItemStore.Word(session.Data, 0x4d00) != mana ||
            ItemStore.Read32(session.Data, 0x4eb2) != random || unchecked(ItemStore.Read32(session.Data, 0x3cfa) - initialClock) != 100)
            throw new InvalidDataException($"Charged {spellName} completion differs from the native narrative, map, resources or deferred time.");
        var canceled = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock());
        ItemStore.Put(canceled.Data, 0xb6, ItemStore.Word(nativeBefore, 0xb6));
        ItemStore.Put(canceled.Data, 0x412c, 48 * 32); ItemStore.Put(canceled.Data, 0x412e, 40 * 32);
        ushort canceledHandle = AttachItem(canceled, image, Convert.FromHexString(use.GetProperty("itemBeforeHex").GetString()!));
        CastingView canceledTarget = canceled.UseBagComposition(canceledHandle).Casting!;
        OpeningSnapshot cancel = canceled.CancelTarget(canceledTarget.Id);
        if (cancel.Message != "Command Aborted." || canceled.Data[0x98] != 0 ||
            ItemStore.Word(canceled.Data, 0x830) != 0xffff || ItemStore.Word(canceled.Data, 0x32a) != 0 ||
            ItemStore.Word(canceled.Data, 0x32e) != 100 || ItemStore.Read32(canceled.Data, 0x3cfa) != initialClock ||
            !canceled.ItemRecords[canceledHandle].SequenceEqual(Convert.FromHexString(use.GetProperty("itemAfterHex").GetString()!)))
            throw new InvalidDataException($"Charged {spellName} cancellation refunded the charge or advanced time.");
        Console.WriteLine($"PASS charged {spellName} wand: native charge/knowledge mutation, mana-free target, effect text, deferred time and cancellation.");
    }

    static void CheckLateRefusalRetry(NeImage image, byte[] definitions)
    {
        var cachedWorld = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var cachedItems = new ItemStore(cachedWorld, image);
        var cachedLevels = new LevelWorld(cachedWorld, cachedItems, image,
            readLocalClock: () => new DateTime(2026, 10, 17, 23, 59, 59));
        cachedWorld.Player.Data[0x4eb6] = 1;
        cachedLevels.Enter(1, 0); cachedLevels.Enter(2, 0); cachedLevels.Enter(3, 0);
        byte[] metadata = cachedWorld.Player.Data.AsSpan(0x3d86 + 3 * 36, 36).ToArray();
        byte[] payload = LevelStorage.Encode(cachedWorld.Player.Data, cachedLevels.World.MapObjects,
            index => cachedLevels.ObjectHandles[index], cachedItems.Record);
        var memory = new Dictionary<byte, byte[]> { [3] = payload };
        var disk = new Dictionary<ushort, byte[]>();
        ushort detectionSubtype = (ushort)Enumerable.Range(0, 20).First(index =>
            ItemStore.Word(definitions, 0x22d1 + index * 14) == 105 && ItemStore.Word(definitions, 0x22d3 + index * 14) == 1);
        foreach (bool identify in new[] { false, true })
        {
            (OpeningGameSession Session, ushort Handle, ushort Charges) Create(bool withCache)
            {
                var session = new OpeningGameSession(image, [45, 45, 45, 45],
                    timeProvider: new OpeningCastingSelfTest.CastingClock());
                metadata.CopyTo(session.Data[(0x3d86 + 3 * 36)..]);
                ItemStore.Put(session.Data, 0x3d8c + 3 * 36, 0x4006);
                session.RestoreStepCachePayloads(withCache ? memory : new Dictionary<byte, byte[]>(), disk, 0x4008);
                // A valid due Rune effect reaches the real destination preflight only at action completion.
                session.Data.Slice(0x4e1e, 10).Clear();
                ItemStore.Put(session.Data, 0x4e1e, 1); ItemStore.Put(session.Data, 0x4e20, 127);
                ItemStore.Put(session.Data, 0x508, 1);
                session.Data[0x4c56] = 11; session.Data[0x4c57] = 4; session.Data[0x4c58] = 9;
                uint random = 0;
                byte[] item = ChargedItemFactoryRules.Create(new(64, identify ? (ushort)2 : detectionSubtype, identify ? (ushort)4 : (ushort)3, 10), definitions, ref random);
                ushort charges = ItemStore.Word(item, 14);
                ushort handle = AttachItem(session, image, item);
                return (session, handle, charges);
            }
            OpeningSnapshot Prepare(OpeningGameSession session, ushort handle)
            {
                OpeningSnapshot snapshot = session.UseBagComposition(handle);
                while (snapshot.Casting is { Phase: "animation", Sequence: < 11 } frame)
                    snapshot = session.AdvanceCast(frame.Id, frame.Sequence);
                return snapshot;
            }
            OpeningSnapshot Finish(OpeningGameSession session, CastingView pending) => identify
                ? session.SelectIdentifyItem(pending.Id, null) : session.AdvanceCast(pending.Id, pending.Sequence);
            var attempt = Create(false);
            string before = JsonSerializer.Serialize(TurnStepDriver.ExportState(attempt.Session));
            OpeningSnapshot prepared = Prepare(attempt.Session, attempt.Handle);
            CastingView pending = prepared.Casting ?? throw new InvalidDataException("Charged retry test did not reach its suspended UI stage.");
            bool refused = false;
            try { Finish(attempt.Session, pending); }
            catch (NotSupportedException error) when (error.Message == "Rune of Return selected a floor without a resolved cache payload.") { refused = true; }
            if (!refused || JsonSerializer.Serialize(TurnStepDriver.ExportState(attempt.Session)) != before || attempt.Session.SnapshotBagComposition().Casting is not null)
                throw new InvalidDataException("Late charged action refusal did not restore the whole command, heap and RNG.");
            attempt.Session.RestoreStepCachePayloads(memory, disk, 0x4008);
            var retry = Prepare(attempt.Session, attempt.Handle);
            Finish(attempt.Session, retry.Casting!);
            if (ItemStore.Word(attempt.Session.ItemRecords[attempt.Handle], 14) != attempt.Charges - 4)
                throw new InvalidDataException("Retrying a refused charged action skipped or repeated its charge debit.");
            var control = Create(true);
            var controlPrepared = Prepare(control.Session, control.Handle);
            Finish(control.Session, controlPrepared.Casting!);
            if (JsonSerializer.Serialize(TurnStepDriver.ExportState(attempt.Session)) != JsonSerializer.Serialize(TurnStepDriver.ExportState(control.Session)))
                throw new InvalidDataException("Charged refusal/retry differs from the uninterrupted control state.");
        }
        Console.WriteLine("PASS charged detection and Identify late Rune refusal -> cache restoration -> whole-command retry matches uninterrupted control.");
    }
    static void CheckCompoundChargedSave(NeImage image, byte[] definitions)
    {
        uint random = 0;
        byte[] item = ChargedItemFactoryRules.Create(new(64, 2, 3, 3), definitions, ref random);
        Array.Resize(ref item, 42); item.AsSpan(12).Clear();
        item[8] = 0x64; item[9] = 3; item[10] = 0x33;
        ItemStore.Put32(item, 2, 1); ItemStore.Put(item, 14, 11);
        ItemStore.Put(item, 22, 0x1000);
        ItemStore.Put(item, 32, 0x1064); ItemStore.Put(item, 36, 20); ItemStore.Put(item, 38, 8);
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: clock);
        ushort handle = AttachItem(session, image, item);
        session.TransferItem(handle, "hand"); ItemStore.Put(session.Data, 0xb6, 0);
        ItemStore.Put(session.Data, 0x4cfc, 1); ItemStore.Put(session.Data, 0x4cfe, 100);
        byte[] save = session.EncodeApplicationSave();
        string? path = Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
        if (!string.IsNullOrWhiteSpace(path))
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "compound-charged.sav"), save);
        var restored = OpeningGameSession.RestoreApplicationSave(image, save, timeProvider: clock);
        ushort source = restored.Snapshot().Equipment.Single(slot => slot.Slot == 7).Handle;
        var used = restored.UseSelection(7);
        for (int frame = 0; used.Casting is { Phase: "animation" } pending && frame < 64; frame++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(140));
            used = restored.AdvanceCast(pending.Id, pending.Sequence);
        }
        byte[] after = restored.ItemRecords[source];
        uint debit = BinaryPrimitives.ReadUInt32LittleEndian(definitions.AsSpan(0x22d9 + 2 * 14));
        if (used.Health != 21 || ItemStore.Word(after, 14) != 7 || ItemStore.Read32(after, 2) != unchecked(1u - debit))
            throw new InvalidDataException("Compound charged save lost ordered healing or table debit.");
        var final = OpeningGameSession.RestoreApplicationSave(image, restored.EncodeApplicationSave(), timeProvider: clock);
        ushort finalSource = final.Snapshot().Equipment.Single(slot => slot.Slot == 7).Handle;
        if (!final.ItemRecords[finalSource].SequenceEqual(after))
            throw new InvalidDataException("Compound charged save round-trip changed live descriptors.");
    }

    static void CheckChargedSaveReload(NeImage image, byte[] definitions)
    {
        foreach (var (kind, subtype) in new[] { ((ushort)3, (ushort)0), ((ushort)4, (ushort)0), ((ushort)3, (ushort)1), ((ushort)4, (ushort)2) })
        {
            uint random = 0;
            byte[] item = ChargedItemFactoryRules.Create(new(64, subtype, kind, 10), definitions, ref random);
            MerchantIdentificationRules.Apply(item, new byte[65536]);
            var session = new OpeningGameSession(image, [45, 45, 45, 45]);
            AttachItem(session, image, item);
            byte[] save = session.EncodeApplicationSave();
            var restored = OpeningGameSession.RestoreApplicationSave(image, save);
            var target = restored.SnapshotBagComposition().Bag.Single(entry => restored.ItemRecords[entry.Handle][0] == kind && restored.ItemRecords[entry.Handle][1] == subtype);
            byte[] record = restored.ItemRecords[target.Handle];
            if (!target.CanUse || record.Length != (subtype == 0 ? 22 : 32))
                throw new InvalidDataException("Saved identified charged item was not restored as a usable compact record.");
            OpeningSnapshot used = restored.UseBagComposition(target.Handle);
            if (used.Casting is { Phase: "item-selection" } selection) restored.SelectIdentifyItem(selection.Id, null);
            else if (used.Casting is { Phase: "target" } selectionTarget) restored.CancelTarget(selectionTarget.Id);
        }
        Console.WriteLine("PASS identified empty and positive-charge wand/staff factory -> application save -> fresh restore -> use.");
    }
    static void CheckUnsupportedChargedItems(NeImage image, byte[] definitions)
    {
        foreach (var (kind, subtype) in new[] { ((ushort)3, (ushort)6), ((ushort)3, (ushort)7), ((ushort)4, (ushort)2), ((ushort)4, (ushort)3), ((ushort)4, (ushort)4) })
        {
            uint random = 0; byte[] item = ChargedItemFactoryRules.Create(new(64, subtype, kind, 0), definitions, ref random);
            var session = new OpeningGameSession(image, [45, 45, 45, 45]); ushort handle = AttachItem(session, image, item);
            if (kind != 4 || subtype != 2)
            {
                if (!session.SnapshotBagComposition().Bag.Single(entry => entry.Handle == handle).CanUse)
                    throw new InvalidDataException($"Recovered charged producer kind{kind} subtype{subtype} was not offered for use.");
                // Full native effect, charge, expiry and refusal comparisons live in the parameterized step suite.
                continue;
            }
            if (!session.SnapshotBagComposition().Bag.Single(entry => entry.Handle == handle).CanUse)
                throw new InvalidDataException("Recovered Identify staff was not offered for use.");
            uint beforeClock = ItemStore.Read32(session.Data, 0x3cfa);
            ushort beforeCharges = ItemStore.Word(session.ItemRecords[handle], 14);
            OpeningSnapshot selection = session.UseBagComposition(handle);
            if (selection.Casting is not { Phase: "item-selection" } pending ||
                ItemStore.Word(session.ItemRecords[handle], 14) != beforeCharges - 4 || selection.Clock != beforeClock)
                throw new InvalidDataException("Identify staff did not consume its charge before selection.");
            OpeningSnapshot cancelled = session.SelectIdentifyItem(pending.Id, null);
            if (cancelled.Casting is not null || cancelled.Clock != beforeClock + 100 || (session.Data[0x3d81] & 4) == 0)
                throw new InvalidDataException("Identify staff cancel did not finish knowledge and action time.");
        }
        uint seed = 0; byte[] supported = ChargedItemFactoryRules.Create(new(64, 3, 3, 0), definitions, ref seed);
        foreach (Action<byte[]> mutate in new Action<byte[]>[] { raw => raw[8] ^= 1, raw => raw[10] = 0x12, raw => raw[22]++ })
        {
            byte[] changed = supported.ToArray(); mutate(changed);
            if (!ChargedItemUseRules.TryRead(changed, definitions, out _)) continue;
            throw new InvalidDataException("An altered descriptor unexpectedly matched the factory-profile reader.");
        }
        byte[] repriced = supported.ToArray(); repriced[2]++;
        if (!ChargedItemUseRules.IsSupported(repriced, definitions))
            throw new InvalidDataException("A native-valid stored price was rejected.");
        byte[] repricedCharge = supported.ToArray(); repricedCharge[14] += 4;
        if (!ChargedItemUseRules.IsSupported(repricedCharge, definitions))
            throw new InvalidDataException("A native-valid charge/price divergence was rejected.");
        var alternate = new OpeningGameSession(image, [45, 45, 45, 45]); byte[] recovered = supported.ToArray(); recovered[26] = 0;
        ItemStore.Put(alternate.Data, 0xb6, 0);
        ushort recoveredHandle = AttachItem(alternate, image, recovered);
        ushort initialCharge = ItemStore.Word(recovered, 14);
        if (!alternate.SnapshotBagComposition().Bag.Single(entry => entry.Handle == recoveredHandle).CanUse ||
            alternate.UseBagComposition(recoveredHandle).Casting is not null || ItemStore.Word(alternate.ItemRecords[recoveredHandle], 14) != initialCharge - 4)
            throw new InvalidDataException("The recovered non-factory charged producer was not executed.");
        var teleport = new OpeningGameSession(image, [45,45,45,45], timeProvider: new OpeningCastingSelfTest.CastingClock()); byte[] teleportItem = supported.ToArray(); teleportItem[26]=25;
        ItemStore.Put(teleport.Data,0xb6,0); ushort teleportHandle=AttachItem(teleport,image,teleportItem);
        ushort teleportCharge=ItemStore.Word(teleportItem,14);
        var teleported=teleport.UseBagComposition(teleportHandle);
        if(teleported.Casting is not null||ItemStore.Word(teleport.ItemRecords[teleportHandle],14)!=teleportCharge-4)
            throw new InvalidDataException("Former charged Teleport refusal did not complete with one charge debit.");
        var guarded = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock()); byte[] unsupported = supported.ToArray(); ItemStore.Put(unsupported,22,0x108f); ItemStore.Put(unsupported,26,0);
        ItemStore.Put(guarded.Data, 0xb6, 0);
        ushort unsupportedHandle = AttachItem(guarded, image, unsupported);
        if (!guarded.SnapshotBagComposition().Bag.Single(entry => entry.Handle == unsupportedHandle).CanUse)
            throw new InvalidDataException("Charged use availability reverted to factory-profile recognition.");
        ushort sleepCharge = ItemStore.Word(guarded.ItemRecords[unsupportedHandle], 14);
        uint sleepClock = ItemStore.Read32(guarded.Data, 0x3cfa);
        if (guarded.UseBagComposition(unsupportedHandle).Casting is not null ||
            ItemStore.Word(guarded.ItemRecords[unsupportedHandle], 14) != sleepCharge - 4 ||
            ItemStore.Read32(guarded.Data, 0x3cfa) != sleepClock + 100)
            throw new InvalidDataException("Former charged sleep refusal did not complete with one charge debit and ordinary time.");
        ItemStore.Put(guarded.ItemRecords[unsupportedHandle], 22, 0x9069);
        ItemStore.Put(guarded.ItemRecords[unsupportedHandle], 24, 120);
        ushort healingCharge=ItemStore.Word(guarded.ItemRecords[unsupportedHandle],14);
        if(guarded.UseBagComposition(unsupportedHandle).Casting is not null||ItemStore.Word(guarded.ItemRecords[unsupportedHandle],14)!=healingCharge-4||
            ItemStore.Word(guarded.Data,0x4e20)!=105||ItemStore.Word(guarded.Data,0x4e22)!=0)
            throw new InvalidDataException("Charged delayed healing did not debit once and retain its pending callback.");
        ItemStore.Put(guarded.ItemRecords[unsupportedHandle],26,32);
        var trapSession = OpeningGameSession.RestoreApplicationSave(image, guarded.EncodeApplicationSave(), timeProvider: new OpeningCastingSelfTest.CastingClock());
        ushort trapHandle = trapSession.SnapshotBagComposition().Bag.Single(entry => entry.CanUse).Handle;
        if (trapSession.UseBagComposition(trapHandle).Casting is not null)
            throw new InvalidDataException("Charged delayed Create Traps did not complete its item command.");
        ItemStore.Put(guarded.ItemRecords[unsupportedHandle],26,31);
        var targetSession = OpeningGameSession.RestoreApplicationSave(image, guarded.EncodeApplicationSave(), timeProvider: new OpeningCastingSelfTest.CastingClock());
        ushort targetHandle = targetSession.SnapshotBagComposition().Bag.Single(entry => entry.CanUse).Handle;
        if (targetSession.UseBagComposition(targetHandle).Casting is not null)
            throw new InvalidDataException("Charged delayed target did not complete its item command.");
        ItemStore.Put(guarded.ItemRecords[unsupportedHandle],26,36);
        byte[] guardedData = guarded.Data.ToArray();
        var guardedRecords = guarded.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refusedUnsupported = false;
        try { guarded.UseBagComposition(unsupportedHandle); }
        catch (NotSupportedException error) when (error.Message.Contains("1080:0332", StringComparison.Ordinal)) { refusedUnsupported = true; }
        if (!refusedUnsupported || !guarded.Data.SequenceEqual(guardedData) || guarded.ItemRecords.Count != guardedRecords.Count ||
            guardedRecords.Any(pair => !guarded.ItemRecords.TryGetValue(pair.Key, out var raw) || !raw.SequenceEqual(pair.Value)))
            throw new InvalidDataException("Unrecovered charged descriptor composition did not refuse before mutation.");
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
}
