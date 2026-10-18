using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningShieldSelfTest
{
    public static void Run(NeImage[] games)
    {
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], startingSpell: 5, randomSeed: 0x12345678, timeProvider: clock);
        ushort Defense() => ItemStore.Word(session.Data, 0x4d0e);
        int Count()
        {
            ushort handle = ItemStore.Word(session.Data, 0x4ce6);
            return (ItemStore.Word(session.Data, 0x4e1e) == 0 ? 0 : 1) + (handle == 0 ? 0 : ItemStore.Word(session.ItemRecords[handle], 0));
        }
        ushort initialDefense = Defense(); var initial = session.Snapshot(); uint random = ItemStore.Read32(session.Data, 0x4eb2);
        Require(initial.Spells.Single().CanCast, "Learned Shield is unavailable.");
        var started = session.CastSpell(5);
        Require(started.Casting is { SpellIndex: 5, Phase: "animation" } && started.Casting.Points.Length == 100 && started.Casting.Points.All(point => point.Color == "#ffffff"), "Shield did not start its inversion-point batch.");
        Require(Defense() == initialDefense && Count() == 0 && started.Clock == initial.Clock, "Shield bonus/expiry/time preceded its animation.");
        for (int i = 0; i < 200; i++) random = OriginalRandomRules.Next(random, 32).State;
        Require(ItemStore.Read32(session.Data, 0x4eb2) == random, "Shield first batch consumed more than200 RNG draws.");
        Complete(started);
        Require(Count() == 1 && Defense() == unchecked((ushort)(initialDefense + 6)), "First Shield bonus/expiry is incorrect.");
        for (int i = 1; i < 5; i++) Complete(session.CastSpell(5));
        Require(Count() == 5 && Defense() == unchecked((ushort)(initialDefense + 30)), "Shield did not reach its native five-layer limit.");
        ushort pendingHandle = ItemStore.Word(session.Data, 0x4ce6); var before = session.Snapshot();
        var owned = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var prompt = session.CastSpell(5); Require(prompt.Casting is { SpellIndex: 5, Phase: "confirmation" }, "Shield overdraw prompt lost its spell index.");
        random = ItemStore.Read32(session.Data, 0x4eb2); var expected = SpellCastingRules.DebitMana(before.Mana, 1, true, ref random);
        var capped = session.ConfirmCast(prompt.Casting!.Id, true);
        Require(capped.Casting is null && capped.Message.Contains("Nothing happens...", StringComparison.Ordinal) && capped.Clock == before.Clock + 50 && capped.Mana == expected.Mana, "Capped Shield did not charge native mana/time without animation.");
        Require(Count() == 5 && Defense() == unchecked((ushort)(initialDefense + 30)) && ItemStore.Read32(session.Data, 0x4eb2) == random, "Capped Shield changed its layers/defense or consumed animation RNG.");
        Require(owned.Count == session.ItemRecords.Count && owned.All(pair => pair.Value.SequenceEqual(session.ItemRecords[pair.Key])), "Capped Shield changed queue ownership.");
        for (int i = 0; session.Snapshot().Area == 0 && i < 30; i++) session.Move(1);
        Require(session.Snapshot().Area == 1 && Count() == 5, "Active Shield blocked the northern transition.");
        session.Move(1); session.Move(5);
        Require(session.Snapshot().Area == 0 && Count() == 5 && Defense() == unchecked((ushort)(initialDefense + 30)), "Shield did not survive cached town return.");
        session.Move(5); session.Move(5);
        for (int i = 0; Count() != 0 && i < 600; i++) session.Move(i % 2 == 0 ? (ushort)3 : (ushort)7);
        Require(Count() == 0 && Defense() == initialDefense && ItemStore.Word(session.Data, 0x4ce6) == 0 && !session.ItemRecords.ContainsKey(pendingHandle), "Shield did not expire/remove defense/free its pending heap through ordinary turns.");
        Console.WriteLine("PASS playable Shield session: 200 RNG draws/batch, deferred bonus/time, five-layer cap/overdraw, area/cache persistence and expiry/free through real movement.");

        void Complete(OpeningSnapshot snapshot)
        {
            Require(snapshot.Casting is { Phase: "animation" }, "Shield did not begin animation.");
            var frame = snapshot.Casting!; clock.Advance(TimeSpan.FromSeconds(1));
            Require(session.AdvanceCast(frame.Id, frame.Sequence).Casting is null, "Shield animation did not finish.");
        }
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
