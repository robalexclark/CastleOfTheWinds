using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningMagicArrowSelfTest
{
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0], [45,45,45,45], startingSpell:3);
        var before = session.Snapshot(); var state = session.CastSpell(3); var id = state.Casting!.Id;
        if (state.Casting is not { Phase:"target", SpellIndex:3 } || state.Mana != before.Mana-1 || state.Clock != before.Clock) throw new InvalidDataException("Arrow target entry differs.");
        state=session.CancelTarget(id);
        if (state.Casting is not null || state.Clock != before.Clock || state.Mana != before.Mana-1 || session.CancelTarget(id).Clock != state.Clock) throw new InvalidDataException("Arrow cancellation differs.");
        state=session.CastSpell(3);id=state.Casting!.Id;
        var pending = session.Data.ToArray();
        ItemStore.Put(session.Data, 0x3d84, 13);
        ItemStore.Put(session.Data, 0x4be8, 7);
        ItemStore.Put(session.Data, 0x412c, 32);
        ItemStore.Put(session.Data, 0x412e, 32);
        var original = session.Data.ToArray();
        foreach (var (x, y) in new[] { (12, 7), (13, 6), (14, 7), (13, 8) })
        {
            var ignored = session.TargetSpell(id, x, y);
            if (ignored.Casting is not { Phase: "target" } || ignored.Casting.Id != id ||
                !session.Data.SequenceEqual(original))
                throw new InvalidDataException("Off-client Magic Arrow advanced a pending cast.");
        }
        pending.CopyTo(session.Data);
        state=session.TargetSpell(id,13,7); int frames=0;
        if (state.Casting is not { Phase:"animation",SpellIndex:3,Projectile:not null }) throw new InvalidDataException("Arrow projectile did not start.");
        if (session.TargetSpell(id,13,7).Casting!.Sequence!=0) throw new InvalidDataException("Arrow target retry restarted animation.");
        while(state.Casting is not null)
        {
            var frame=state.Casting;
            if(frame.Sequence!=frames || frame.Projectile is null || state.Clock!=before.Clock) throw new InvalidDataException("Arrow frame/deferred time differs.");
            state=session.AdvanceCast(id,frames);var retry=session.AdvanceCast(id,frames);
            if(retry.Clock!=state.Clock || retry.Casting?.Sequence!=state.Casting?.Sequence) throw new InvalidDataException("Arrow frame retry mutated state.");
            frames++;
        }
        if(frames==0 || state.Clock!=before.Clock+50 || state.Mana!=before.Mana-2 || session.TargetSpell(id,13,7).Clock!=state.Clock) throw new InvalidDataException("Arrow completion differs.");
        Console.WriteLine($"PASS playable Magic Arrow session: target/cancel, {frames} original projectile frames, deferred time/mana and target/frame/completion retries.");
    }
}
