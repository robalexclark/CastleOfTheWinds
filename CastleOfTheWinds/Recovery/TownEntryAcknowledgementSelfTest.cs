using System.Reflection;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class TownEntryAcknowledgementSelfTest
{
    public static void Run(NeImage[] games)
    {
        Check(games[0], cachedChoice: false);
        Check(games[0], cachedChoice: true);
        CheckAlreadyReturned(games[0]);
        Console.WriteLine("PASS town36A acknowledgement: native prefix, rollback, cached expiry and exactly-once caller continuation.");
    }

    static void Check(NeImage image, bool cachedChoice)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var items = new ItemStore(world, image);
        byte[] data = world.Player.Data;
        data[0x4eb6] = 1;
        ItemStore.Put32(data, 0x3cfa, 36000);
        Action? acknowledge = null;
        int prompts = 0;
        bool rejectPage = false;
        var pages = new List<(ushort Count, ushort Page)>();
        var levels = new LevelWorld(world, items, image,
            readLocalClock: () => new DateTime(1993, 8, 7, 14, 22, 9),
            presentStory: (count, page) =>
            {
                if (rejectPage) throw new NotSupportedException("Test presenter refuses the post-acknowledgement page.");
                pages.Add((count, page));
            },
            presentAcknowledgement: (title, text, onAck) =>
            {
                Require(title == 0x157 && text == 0x36a, "Town entry selected another modal resource.");
                prompts++;
                acknowledge = onAck;
            });
        if (cachedChoice)
        {
            levels.Enter(1, 0);
            levels.Enter(0, 0);
            var memory = (Dictionary<ushort, byte[]>)typeof(LevelWorld)
                .GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
            byte[] old = memory[1];
            Require(ItemStore.Word(old, 14) == 0, "Town cache unexpectedly contains a pending expiry queue.");
            // Same native cache record layout as CachedEntryChoiceSelfTest: one
            // queued effect103 at expiry, supplied as a varied valid input.
            byte[] cached = new byte[old.Length + 14];
            old.AsSpan(0, 16).CopyTo(cached);
            old.AsSpan(16).CopyTo(cached.AsSpan(30));
            ItemStore.Put(cached, 4, 1); ItemStore.Put(cached, 6, 0x67);
            for (int offset = 8; offset <= 12; offset += 2) ItemStore.Put(cached, offset, 0);
            ItemStore.Put(cached, 14, 1); ItemStore.Put(cached, 16, 1); ItemStore.Put(cached, 18, 1);
            memory[1] = cached;
            ItemStore.Put32(data, 0x3cfa, 42000);
            ItemStore.Put(data, 0x4d04, 1); ItemStore.Put32(data, 0x4d06, 0); ItemStore.Put32(data, 0x4d0a, 0);
        }
        ushort parchment = items.Allocate(Kind20ItemFactoryRules.Create(1));
        Require(items.Append(items.PlayerSlot(13), parchment), "Town acknowledgement setup could not carry its parchment.");
        Require(items.PlayerSlot(7) == 0, "Town acknowledgement setup expected an empty free hand.");
        uint factoryRandom = ItemStore.Read32(data, 0x4eb2);
        ushort potion = items.Allocate(ConsumableItemFactoryRules.Create(new(64, 0, 1, 0),
            ItemDataRecovery.ReadBuilderSegment(image), StartingSpellRecovery.ReadTable(image), ref factoryRandom));
        Require(items.InsertPlayer(7, potion), "Original water potion did not fit the free hand.");
        ItemStore.Put32(data, 0x4eb2, factoryRandom);
        ItemStore.Put(data, 0x4158, ushort.MaxValue);
        ItemStore.Put(data, 0x415a, ushort.MaxValue);
        uint clock = ItemStore.Read32(data, 0x3cfa);
        var callerOrder = new List<int>();
        levels.Enter(1, 0);
        levels.AfterEntry(() =>
        {
            callerOrder.Add(1);
            ItemStore.Put32(data, 0x3cfa, unchecked(ItemStore.Read32(data, 0x3cfa) + 37));
        });
        levels.AfterEntry(() => callerOrder.Add(2));
        Require(prompts == 1 && acknowledge is not null && levels.HasCachedEntryContinuation && !levels.HasSpellChoice &&
            ItemStore.Word(data, 0x96) == 1 && ItemStore.Word(data, 0x484) == 1 && (data[0x4eb7] & 0x88) == 0x80 &&
            data[0x4d30] == 0 && data[0x3d94 + 36] != 21 && !items.Records.ContainsKey(parchment) &&
            pages.Count == 0 && callerOrder.Count == 0 && ItemStore.Read32(data, 0x3cfa) == clock,
            "Town36A did not suspend after parchment consumption and before flags, page2, expiry or caller work.");
        Require(items.PlayerSlot(7) == potion && ItemStore.Word(data, 0x4158) == 7 &&
            ItemStore.Word(data, 0x415a) == ushort.MaxValue,
            "Parchment consumption did not map the original free-hand potion as its sole Use-menu entry.");

        byte[] pendingData = data.ToArray();
        var pendingRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        rejectPage = true;
        try { acknowledge!(); throw new InvalidOperationException("Expected a refused acknowledgement continuation."); }
        catch (NotSupportedException) { }
        Require(data.SequenceEqual(pendingData) && items.Records.Count == pendingRecords.Count &&
            pendingRecords.All(pair => items.Records.TryGetValue(pair.Key, out var value) && value.SequenceEqual(pair.Value)) &&
            levels.HasCachedEntryContinuation && !levels.HasSpellChoice && pages.Count == 0 && callerOrder.Count == 0,
            "Refused town acknowledgement lost pending ownership or changed its entry checkpoint.");
        rejectPage = false;
        acknowledge!();
        Require(pages.SequenceEqual(new[] { ((ushort)1, (ushort)2) }) && (data[0x4eb7] & 8) != 0 &&
            data[0x4d30] == 1 && data[0x3d94 + 36] == 21,
            "Town acknowledgement did not publish its flag, page2 and redirected connection exactly once.");
        if (cachedChoice)
        {
            Require(levels.HasSpellChoice && levels.HasCachedEntryContinuation && callerOrder.Count == 0 &&
                ItemStore.Word(data, 0x484) == 1 && (data[0x4eb7] & 128) != 0 && ItemStore.Read32(data, 0x3cfa) == clock,
                "Town acknowledgement did not transfer its entry and caller continuation to cached expiry.");
            for (int choices = 0; levels.HasSpellChoice && choices < 4; choices++)
                levels.ChooseLevelUpSpell(levels.PendingSpellChoices[0]);
        }
        Require(!levels.HasSpellChoice && !levels.HasCachedEntryContinuation &&
            ItemStore.Word(data, 0x484) == 0 && (data[0x4eb7] & 128) == 0 &&
            callerOrder.SequenceEqual(new[] { 1, 2 }) && ItemStore.Read32(data, 0x3cfa) == clock + 37,
            "Town continuation lost caller order, duplicated time or left native entry flags pending.");
        byte[] completed = data.ToArray();
        try { acknowledge!(); throw new InvalidOperationException("A duplicate town acknowledgement was accepted."); }
        catch (ArgumentException) { }
        Require(data.SequenceEqual(completed) && pages.Count == 1 && callerOrder.SequenceEqual(new[] { 1, 2 }),
            "A duplicate town acknowledgement repeated gameplay work.");
    }

    static void CheckAlreadyReturned(NeImage image)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var items = new ItemStore(world, image);
        byte[] data = world.Player.Data;
        data[0x4eb6] = 1; data[0x4eb7] |= 8; data[0x4d30] = 1;
        ItemStore.Put32(data, 0x3cfa, 36000);
        ushort first = items.Allocate(Kind20ItemFactoryRules.Create(1));
        ushort second = items.Allocate(Kind20ItemFactoryRules.Create(1));
        Require(items.Append(items.PlayerSlot(13), first) && items.Append(items.PlayerSlot(13), second),
            "Duplicate parchment setup could not carry both original items.");
        ItemStore.Put(data, 0x4158, ushort.MaxValue);
        int prompts = 0, pages = 0, callers = 0;
        var levels = new LevelWorld(world, items, image,
            readLocalClock: () => new DateTime(1993, 8, 7, 14, 22, 9),
            presentStory: (_, _) => pages++, presentAcknowledgement: (_, _, _) => prompts++);
        levels.Enter(1, 0);
        levels.AfterEntry(() => callers++);
        Require(!items.Records.ContainsKey(first) && items.Records.ContainsKey(second) &&
            prompts == 0 && pages == 0 && callers == 1 && !levels.HasCachedEntryContinuation &&
            ItemStore.Word(data, 0x484) == 0 && (data[0x4eb7] & 0x88) == 8 && data[0x4d30] == 1 &&
            data[0x3d94 + 36] == 21 && ItemStore.Read32(data, 0x3cfa) == 36000,
            "A returned parchment flag suppressed consumption, repeated the modal, or lost the entry tail.");
        Require(ItemStore.Word(data, 0x4158) == ushort.MaxValue,
            "Native04c4 with no eligible fixed-slot or belt items must retain unused mapping words.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
