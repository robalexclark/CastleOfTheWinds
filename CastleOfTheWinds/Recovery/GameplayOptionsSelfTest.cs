using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class GameplayOptionsSelfTest
{
    public static void Run(NeImage[] games)
    {
        int[] offsets = [0x4c6e, 0xb2, 0x5b2, 0xb4, 0xb6, 0x4c5a, 0x9e];
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock());
        byte[] before = session.Data.ToArray();
        var opened = session.OpenGameplayOptions();
        Require(!session.Supports(1) && !session.Supports(9), "Options dialog advertised movement or stairs.");
        Require(session.Data.SequenceEqual(before) && opened.GameplayOptions!.Checks.SequenceEqual(offsets.Select(offset => ItemStore.Word(before, offset) != 0)),
            "Opening options changed gameplay or lost native checkbox defaults.");
        foreach (Action action in new Action[] { () => session.Move(1), () => session.EncodeApplicationSave(), () => session.ResolveGameplayOptions([]) })
        {
            try { action(); throw new InvalidOperationException("Invalid options command was accepted."); }
            catch (NotSupportedException) { }
            catch (ArgumentException) { }
            Require(session.Data.SequenceEqual(before) && session.Snapshot().GameplayOptions is not null, "Options refusal changed state or closed the dialog.");
        }
        var defaults = opened.GameplayOptions ?? throw new InvalidOperationException("Options dialog missing.");
        bool[] checks = defaults.Checks.Select(value => !value).ToArray();
        checks[6] = defaults.Checks[6];
        var result = session.ResolveGameplayOptions(checks);
        for (int index = 0; index < offsets.Length; index++) ItemStore.Put(before, offsets[index], checks[index] ? (ushort)1 : (ushort)0);
        Require(result.GameplayOptions is null && session.Data.SequenceEqual(before), "OK changed more than the seven option words.");
        var restored = OpeningGameSession.RestoreApplicationSave(games[0], session.EncodeApplicationSave(), timeProvider: new OpeningCastingSelfTest.CastingClock());
        Require(ItemStore.Word(restored.Data, 0xb2) == (checks[1] ? 1 : 0), "Native saved Run option did not survive reload.");
        Console.WriteLine("PASS gameplay options: original defaults, modal refusal and Run-option save reload.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
