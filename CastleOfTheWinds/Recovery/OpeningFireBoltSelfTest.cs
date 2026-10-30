using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningFireBoltSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunSpell(games, 15, "Fire Bolt", 226);
        RunSpell(games, 16, "Lightning Bolt", 234);
    }

    static void RunSpell(NeImage[] games, int spellIndex, string spellName, ushort iconBase)
    {
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], startingSpell: 0);
        int row = 0x63a + spellIndex * 12;
        StartingSpellRecovery.ReadTable(games[0]).AsSpan(spellIndex * 12, 12).CopyTo(session.Data.Slice(row, 12));
        session.Data[row + 4] = 3;
        ItemStore.Put(session.Data, row + 6, 50);
        ItemStore.Put(session.Data, 0x81c, unchecked((ushort)spellIndex));

        var before = session.Snapshot();
        if (before.Spells.Single(spell => spell.Index == spellIndex) is not { ManaCost: 3, CanCast: true } learned || learned.Name != spellName)
            throw new InvalidDataException($"{spellName} is not exposed as a learned playable spell.");
        var state = session.CastSpell(spellIndex); Guid id = state.Casting!.Id;
        if (state.Casting is not { Phase: "target" } pending || pending.SpellIndex != spellIndex || state.Mana != before.Mana - 3 || state.Clock != before.Clock)
            throw new InvalidDataException($"{spellName} target entry differs.");
        state = session.CancelTarget(id);
        if (state.Casting is not null || state.Clock != before.Clock || state.Mana != before.Mana - 3 || session.CancelTarget(id).Clock != state.Clock)
            throw new InvalidDataException($"{spellName} cancellation differs.");

        ItemStore.Put(session.Data, 0x4d00, unchecked((ushort)before.Mana));
        state = session.CastSpell(spellIndex); id = state.Casting!.Id;
        state = session.TargetSpell(id, 13, 7); int frames = 0;
        var animation = spellIndex == 15 ? ProjectileAnimationRules.FireBolt(new(before.X, before.Y), new(13, 7)) : ProjectileAnimationRules.LightningBolt(new(before.X, before.Y), new(13, 7));
        int expectedIcon = Images.GroupIconIndex(games[0], animation.Icon);
        while (state.Casting is not null)
        {
            var frame = state.Casting;
            if (frame.SpellIndex != spellIndex || frame.Sequence != frames || frame.Projectile is null || frame.Projectile.ResourceIndex != expectedIcon || state.Clock != before.Clock)
                throw new InvalidDataException($"{spellName} projectile frame differs.");
            state = session.AdvanceCast(id, frames);
            var retry = session.AdvanceCast(id, frames);
            if (retry.Clock != state.Clock || retry.Casting?.Sequence != state.Casting?.Sequence)
                throw new InvalidDataException($"{spellName} frame retry mutated state.");
            frames++;
        }
        if (frames == 0 || state.Clock != before.Clock + 50 || state.Mana != before.Mana - 3 || session.TargetSpell(id, 13, 7).Clock != state.Clock)
            throw new InvalidDataException($"{spellName} projectile completion differs.");
        Console.WriteLine($"PASS playable {spellName} session: target/cancel, {frames} projectile frames from its native icon group, deferred time/mana and retry idempotence.");
    }
}
