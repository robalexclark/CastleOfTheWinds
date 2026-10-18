using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningPhaseDoorSelfTest
{
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0], [45,45,45,45], startingSpell:4, randomSeed:0x12345678);
        var before = session.Snapshot(); var state = session.CastSpell(4); var id = state.Casting!.Id;
        if (state.Mana != before.Mana - 1 || state.Clock != before.Clock || !state.Spells.All(spell => !spell.CanCast)) throw new InvalidDataException("Phase Door entry/input gate differs.");
        var origin = (before.X, before.Y); (short X, short Y)? destination = null;
        for (int sequence = 0; sequence < 32; sequence++)
        {
            var frame = state.Casting!;
            if (frame.SpellIndex != 4 || frame.Sequence != sequence || frame.Points.Length != 64 || frame.Appearing != (sequence >= 16) || state.Clock != before.Clock)
                throw new InvalidDataException("Phase Door staged frame differs.");
            if (sequence < 16 && (state.X,state.Y) != origin) throw new InvalidDataException("Phase Door relocated before disappearing.");
            if (sequence == 16) { destination=(state.X,state.Y); if (destination==origin) throw new InvalidDataException("Phase Door did not relocate."); _=session.Scene(); }
            if (sequence > 16 && (state.X,state.Y) != destination) throw new InvalidDataException("Phase Door relocated twice.");
            byte[] saved = session.Data.ToArray();
            foreach (Action invalid in new Action[] { () => session.Move(1), () => session.AdvanceCast(Guid.NewGuid(),sequence), () => session.AdvanceCast(id,sequence+1) })
            {
                bool rejected = false; try { invalid(); } catch (ArgumentException) { rejected = true; } catch (NotSupportedException) { rejected = true; }
                if (!rejected || !session.Data.SequenceEqual(saved)) throw new InvalidDataException("Invalid Phase Door input mutated state.");
            }
            state = session.AdvanceCast(id,sequence);
            var retry = session.AdvanceCast(id,sequence);
            if (retry.Clock != state.Clock || retry.Casting?.Sequence != state.Casting?.Sequence || retry.X != state.X || retry.Y != state.Y)
                throw new InvalidDataException("Phase Door frame retry mutated state.");
        }
        if (state.Casting is not null || state.Clock != before.Clock + 50 || state.Mana != before.Mana-1 || !state.Spells.Single().CanCast)
            throw new InvalidDataException("Phase Door completion differs.");
        Console.WriteLine("PASS playable Phase Door session:32 staged frames, deferred relocation/time, current scene, mana, input gate and boundary/completion retry safety.");
    }
}
