using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningDetectSelfTest
{
    public static void Run(NeImage[] games)
    {
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], startingSpell: 1, randomSeed: 0x12345678, timeProvider: clock);
        var before = session.Snapshot(); uint random = ItemStore.Read32(session.Data, 0x4eb2);
        var started = session.CastSpell(1);
        Require(started.Casting is { SpellIndex: 1, Phase: "animation", Sequence: 0 } && started.Casting.Points.Length == 0 && started.Casting.Arcs is [{ Radius: 16 }], "Detection did not start its original ring frame.");
        Require(started.Clock == before.Clock + 300 && started.Mana == before.Mana - 1 && ItemStore.Read32(session.Data, 0x4eb2) == random, "Detection did not prepay time/mana without animation RNG.");
        for (int sequence = 0; sequence < 12; sequence++)
        {
            var frame = session.Snapshot().Casting!; Require(frame.Sequence == sequence, "Detection skipped an animation frame.");
            byte[] guarded = session.Data.ToArray(); bool rejected = false;
            try { session.Move(1); } catch (NotSupportedException) { rejected = true; }
            Require(rejected && session.Data.SequenceEqual(guarded), "Detection animation permitted a game action.");
            clock.Advance(TimeSpan.FromMilliseconds(140)); var next = session.AdvanceCast(frame.Id, frame.Sequence);
            Require(next.Clock == before.Clock + 300 && ItemStore.Read32(session.Data, 0x4eb2) == random, "Detection frames charged time or consumed RNG again.");
            if (sequence < 11) Require(next.Casting?.Sequence == sequence + 1, "Detection animation ended early.");
            else
            {
                Require(next.Casting is null && next.Message.EndsWith("You sense objects", StringComparison.Ordinal), "Detection did not reveal/notify after its final frame.");
                guarded = session.Data.ToArray(); session.AdvanceCast(frame.Id, frame.Sequence);
                Require(session.Data.SequenceEqual(guarded), "Detection final-frame retry charged/revealed twice.");
            }
        }
        Console.WriteLine("PASS playable detection session: prepaid300-unit time/mana,12 ring frames, unchanged animation RNG/time, modal action blocking and final retry.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
