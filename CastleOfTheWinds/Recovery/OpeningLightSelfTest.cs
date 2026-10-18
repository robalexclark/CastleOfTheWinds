using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningLightSelfTest
{
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], startingSpell: 2, randomSeed: 0x12345678);
        var initial = session.Snapshot(); _ = session.Scene(); uint random = ItemStore.Read32(session.Data, 0x4eb2);
        var pending = session.CastSpell(2); var target = pending.Casting!;
        Require(target is { Phase: "target", SpellIndex: 2 } && pending.Clock == initial.Clock && pending.Mana == initial.Mana - 1, "Light did not debit mana and defer target time.");
        Require(ItemStore.Read32(session.Data, 0x4eb2) == random && ItemStore.Word(session.Data, 0x98) == 6 && ItemStore.Word(session.Data, 0x830) == 2, "Light pending state/RNG differs.");
        foreach (Action action in new Action[] { () => session.Move(1), () => session.Pickup(), () => session.CastSpell(0), () => session.TargetSpell(target.Id, -1, 0), () => session.TargetSpell(target.Id, int.MaxValue, 0), () => session.TargetSpell(target.Id, 0, 28), () => session.TargetSpell(Guid.NewGuid(), 0, 0), () => session.CancelTarget(Guid.NewGuid()) }) Reject(action);
        var canceled = session.CancelTarget(target.Id);
        Require(canceled.Casting is null && canceled.Clock == initial.Clock && canceled.Mana == initial.Mana - 1 && canceled.Message == "Command Aborted.", "Cancel refunded mana or charged deferred time.");
        byte[] repeated = session.Data.ToArray(); session.CancelTarget(target.Id); Require(session.Data.SequenceEqual(repeated), "Repeated cancel mutated state.");
        pending = session.CastSpell(2); target = pending.Casting!;
        var completed = session.TargetSpell(target.Id, initial.X, initial.Y);
        Require(completed.Casting is null && completed.Clock == initial.Clock + 50 && completed.Mana == initial.Mana - 2 && ItemStore.Read32(session.Data, 0x4eb2) == random, "Light completion charged mana/time/RNG incorrectly.");
        Require(ItemStore.Word(session.Data, 0x98) == 0 && ItemStore.Word(session.Data, 0x830) == 0xffff && ItemStore.Word(session.Data, 0x32a) == 0 && ItemStore.Word(session.Data, 0x32e) == 50, "Light completion did not preserve native deferred-time/clear pending fields.");
        repeated = session.Data.ToArray(); session.TargetSpell(target.Id, initial.X, initial.Y); Require(session.Data.SequenceEqual(repeated), "Repeated target charged time twice.");
        _ = session.Scene();
        for (int i = 0; session.Snapshot().Area == 0 && i < 30; i++) session.Move(1);
        Require(session.Snapshot().Area == 1 && session.Scene().Scene.Width == 48, "Current first-area terrain could not render.");
        var scene = session.Scene();
        Require(scene.Scene.Cells.Select(cell => cell.Terrain).SequenceEqual(Enumerable.Range(0, 48 * 40).Select(index => session.Data[0xce2 + (index / 48 * 64 + index % 48) * 3])), "Fixed scene returned a detached initial map.");
        Console.WriteLine("PASS playable Light session: pending/rejected targets, retained mana on cancel, deferred time once, target/cancel retries, raw mode clearing and current town/farm terrain.");

        void Reject(Action action)
        {
            byte[] data = session.Data.ToArray(); var owned = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()); bool rejected = false;
            try { action(); } catch (Exception error) when (error is ArgumentException or NotSupportedException) { rejected = true; }
            Require(rejected && session.Data.SequenceEqual(data) && owned.Count == session.ItemRecords.Count && owned.All(pair => pair.Value.SequenceEqual(session.ItemRecords[pair.Key])), "Rejected target/game action mutated pending spell/data/ownership.");
        }
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
