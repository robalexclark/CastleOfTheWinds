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
        VerifyLiveLoadContext(games[0], session, offsets);
        Console.WriteLine("PASS gameplay options: original defaults, modal refusal and Run-option save reload.");
    }
    static void VerifyLiveLoadContext(NeImage image, OpeningGameSession source, int[] offsets)
    {
        byte[] save = source.EncodeApplicationSave();
        ushort savedRun = ItemStore.Word(source.Data, 0xb2);
        ItemStore.Put32(source.Data, 0x4eb2, 0x13579bdf);
        var options = source.OpenGameplayOptions().GameplayOptions!.Checks.Select(value => !value).ToArray();
        options[0] = true;
        _ = source.ResolveGameplayOptions(options);
        var context = source.CaptureApplicationLoadContext();
        Require(context.ClientHeight % 32 != 0, "Load-context check lost its fractional tile boundary.");
        byte[] unchanged = source.Data.ToArray();
        var loaded = OpeningGameSession.RestoreApplicationSave(image, save, timeProvider: new OpeningCastingSelfTest.CastingClock(), loadContext: context);
        for (int index = 0; index < offsets.Length; index++)
            Require(ItemStore.Word(loaded.Data, offsets[index]) == (index == 1 ? savedRun : context.Options[index]),
                "Load lost a live option or overrode the saved Run word.");
        Require(ItemStore.Word(loaded.Data, 0x412c) == context.ClientWidth && ItemStore.Word(loaded.Data, 0x412e) == context.ClientHeight &&
                ItemStore.Word(loaded.Data, 0x495e) == context.ClientWidth / 32 && ItemStore.Word(loaded.Data, 0x4d68) == context.ClientHeight / 32,
                "Load changed the live client pixels or gameplay viewport.");
        Require(ItemStore.Read32(loaded.Data, 0x4eb2) == context.RandomState,
                "Same-application load rewound the live native RNG.");
        try { _ = OpeningGameSession.RestoreApplicationSave(image, [0, 1], loadContext: context); throw new InvalidOperationException("Bad save accepted."); }
        catch (InvalidDataException) { }
        Require(source.Data.SequenceEqual(unchanged), "Loading or rejecting another game mutated the source session.");

        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        byte[] original = File.ReadAllBytes(Path.Combine(root, "application-save-cache-roundtrip-episode-1.bin"));
        var initial = OpeningGameRecovery.Create(image, [45,45,45,45]).Player.Data;
        ItemStore.Put(initial, 0x4c6e, 1);
        var decoded = NativeApplicationSaveReader.Decode(original, initial);
        Require(decoded.MemoryCaches.Count == 0 && decoded.DiskCaches.Count == decoded.CachePayloads.Count,
                "Use Disk did not reconstruct every saved cache on disk.");
        foreach (var (level, payload) in decoded.CachePayloads)
        {
            int descriptor = 0x3d8c + level * 36;
            ushort token = ItemStore.Word(decoded.Data, descriptor + 2);
            Require(ItemStore.Word(decoded.Data, descriptor) == 0 && token != 0 && decoded.DiskCaches[token].SequenceEqual(payload),
                    "Load lost a disk-cache descriptor or payload.");
        }
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
