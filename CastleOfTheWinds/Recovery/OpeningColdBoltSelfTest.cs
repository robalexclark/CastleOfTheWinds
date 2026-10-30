using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningColdBoltSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunSpell(games, 7, "Cold Bolt");
        RunSpell(games, 13, "Cold Ball");
    }

    static void RunSpell(NeImage[] games, int spell, string name)
    {
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], startingSpell: 0);
        int row = 0x63a + spell * 12;
        StartingSpellRecovery.ReadTable(games[0]).AsSpan(spell * 12, 12).CopyTo(session.Data.Slice(row, 12));
        session.Data[row + 4] = 3;
        ItemStore.Put(session.Data, row + 6, 50);
        ItemStore.Put(session.Data, 0x81c, (ushort)spell);

        var before = session.Snapshot();
        if (before.Spells.Single(candidate => candidate.Index == spell) is not { ManaCost: 3, CanCast: true } learned || learned.Name != name)
            throw new InvalidDataException($"{name} is not exposed as a learned playable spell.");
        var state = session.CastSpell(spell);
        Guid id = state.Casting!.Id;
        if (state.Casting is not { Phase: "target" } || state.Casting.SpellIndex != spell || state.Mana != before.Mana - 3 || state.Clock != before.Clock)
            throw new InvalidDataException($"{name} target entry differs.");
        state = session.CancelTarget(id);
        if (state.Casting is not null || state.Clock != before.Clock || state.Mana != before.Mana - 3 || session.CancelTarget(id).Clock != state.Clock)
            throw new InvalidDataException($"{name} cancellation differs.");

        state = session.CastSpell(spell);
        if (state.Casting is { Phase: "confirmation" })
            state = session.ConfirmCast(state.Casting.Id, true);
        id = state.Casting!.Id;
        if (state.Casting is not { Phase: "target" } || state.Casting.SpellIndex != spell)
            throw new InvalidDataException($"{name} did not resume target selection after overdraw confirmation.");
        state = session.TargetSpell(id, 13, 7);
        int frames = 0;
        ushort icon = ProjectileAnimationRules.ColdBolt(new(before.X, before.Y), new(13, 7)).Icon;
        int expectedIcon = Images.GroupIconIndex(games[0], icon);
        while (state.Casting is not null)
        {
            var frame = state.Casting;
            if (frame.SpellIndex != spell || frame.Sequence != frames || frame.Projectile is null || frame.Projectile.ResourceIndex != expectedIcon || state.Clock != before.Clock)
                throw new InvalidDataException($"{name} frame differs: spell{frame.SpellIndex}, sequence{frame.Sequence}, projectile{frame.Projectile}, clock{state.Clock}/{before.Clock}.");
            state = session.AdvanceCast(id, frames);
            var retry = session.AdvanceCast(id, frames);
            if (retry.Clock != state.Clock || retry.Casting?.Sequence != state.Casting?.Sequence)
                throw new InvalidDataException($"{name} frame retry mutated state.");
            frames++;
        }
        if (frames == 0 || state.Clock != before.Clock + 50 || state.Mana != before.Mana - 6 || session.TargetSpell(id, 13, 7).Clock != state.Clock)
            throw new InvalidDataException($"{name} projectile completion differs.");
        Console.WriteLine($"PASS playable {name} session: target/cancel, {frames} projectile frames from icon group230..233, deferred time/mana and retry idempotence.");
    }
}
