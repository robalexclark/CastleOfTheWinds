using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningCastingSelfTest
{
    public static void Run(NeImage[] games)
    {
        var clock = new CastingClock();
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], randomSeed: 0x12345678, timeProvider: clock);
        var before = session.Snapshot(); uint random = ItemStore.Read32(session.Data, 0x4eb2);
        var started = session.CastSpell(0); var frame = started.Casting!;
        Require(frame is { Phase: "animation", Sequence: 0 } && frame.Points.Length == 100, "Healing did not start its first native animation batch.");
        Require(started.Mana == before.Mana - 1 && started.Clock == before.Clock && started.Health == before.Health, "Healing finished before its animation.");
        for (int i = 0; i < 300; i++) random = OriginalRandomRules.Next(random, 32).State;
        Require(ItemStore.Read32(session.Data, 0x4eb2) == random, "First healing batch consumed the wrong RNG count.");
        Require(!session.Supports(1), "Pending cast permits movement.");
        foreach (Action action in new Action[] { () => session.Move(1), () => session.Pickup(), () => session.Equip(0), () => session.Unequip(0), () => session.CastSpell(0), () => session.AdvanceCast(frame.Id, -1), () => session.AdvanceCast(Guid.NewGuid(), 0), () => session.AdvanceCast(frame.Id, 2) })
            RejectUnchanged(action);
        clock.Advance(TimeSpan.FromMilliseconds(250)); var next = session.AdvanceCast(frame.Id, 0);
        Require(next.Casting is { Sequence: 1 } && next.Clock == before.Clock, "Animation did not defer world time.");
        byte[] repeated = session.Data.ToArray(); var retry = session.AdvanceCast(frame.Id, 0);
        Require(retry.Casting?.Sequence == 1 && session.Data.SequenceEqual(repeated), "Retried animation frame consumed RNG twice.");
        clock.Advance(TimeSpan.FromMilliseconds(750)); var finished = session.AdvanceCast(frame.Id, 1);
        Require(finished.Casting is null && finished.Clock == before.Clock + 50 && finished.Message.Contains("You feel healthier!", StringComparison.Ordinal), "Healing did not finish once at the midnight deadline.");
        repeated = session.Data.ToArray(); session.AdvanceCast(frame.Id, 1);
        Require(session.Data.SequenceEqual(repeated), "Retried final frame charged healing/time twice.");
        for (int i = 0; session.Snapshot().Mana > 0 && i < 20; i++) Complete(session.CastSpell(0));
        Require(session.Snapshot().Mana == 0, "Could not reach native insufficient-mana confirmation.");
        byte[] pending = session.Data.ToArray(); var prompt = session.CastSpell(0);
        Require(prompt.Casting is { Phase: "confirmation" } && !string.IsNullOrEmpty(prompt.Casting.Text) && session.Data.SequenceEqual(pending), "Overdraw prompt debited mana before confirmation.");
        var confirmation = prompt.Casting!; RejectUnchanged(() => session.ConfirmCast(Guid.NewGuid(), true)); RejectUnchanged(() => session.Move(1));
        var canceled = session.ConfirmCast(confirmation.Id, false);
        Require(canceled.Casting is null && session.Data.SequenceEqual(pending), "Declining overdraw changed mana/RNG/time.");
        prompt = session.CastSpell(0); var accepted = session.ConfirmCast(prompt.Casting!.Id, true);
        Require(accepted.Mana == -1, "Confirmed overdraw did not debit mana."); Complete(accepted);
        var other = new OpeningGameSession(games[0], [45, 45, 45, 45], startingSpell: 3);
        bool rejected = false; try { other.CastSpell(0); } catch (ArgumentException) { rejected = true; }
        Require(rejected && other.Snapshot().Spells.All(spell => spell.Index == 3 && spell.CanCast), "Unlearned healing became castable.");
        Console.WriteLine("PASS healing session: modal input, 100-point/RNG batches, midnight deadline, frame retries, cancellation/overdraw, deferred time and learned eligibility.");

        void Complete(OpeningSnapshot snapshot)
        {
            if (snapshot.Casting is not { Phase: "animation" } animation) return;
            clock.Advance(TimeSpan.FromSeconds(1));
            Require(session.AdvanceCast(animation.Id, animation.Sequence).Casting is null, "Healing animation did not complete.");
        }
        void RejectUnchanged(Action action)
        {
            byte[] data = session.Data.ToArray(); var owned = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()); bool rejected = false;
            try { action(); } catch (Exception error) when (error is ArgumentException or NotSupportedException) { rejected = true; }
            Require(rejected && session.Data.SequenceEqual(data) && owned.Count == session.ItemRecords.Count && owned.All(pair => pair.Value.SequenceEqual(session.ItemRecords[pair.Key])), "Rejected casting action mutated player/items.");
        }
    }
    internal sealed class CastingClock : TimeProvider
    {
        DateTimeOffset now = new(2026, 10, 17, 23, 59, 59, 500, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        internal void Advance(TimeSpan elapsed) => now += elapsed;
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
