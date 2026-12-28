using System.IO;
using CastleOfTheWinds.Recovery;
using CastleOfTheWinds.Runtime;

namespace Northkeep;

public static class Encounter
{
    public static OpeningGameSession Load(string root, string file) =>
        OpeningGameSession.Load(new NeImage(Path.Combine(root, "castwind/castle1/CASTLE1.EXE")), File.ReadAllBytes(file), 42);

    public static OpeningGameSession Start(string root, NeImage supplied = null)
    {
        var image = supplied ?? new NeImage(Path.Combine(root, "castwind/castle1/CASTLE1.EXE"));
        var save = File.ReadAllBytes(Path.Combine(root, "CastleOfTheWinds/evidence/ghidra/application-save-generated-level6-episode-1.bin"));
        var game = OpeningGameSession.Load(image, save, 42, [3, 0, 1, 2, 4, 5, 7]);
        game.ResolveTurn();
        game.Step(5); // The demo starts one step before the first exploration reveal.
        return game;
    }
}
