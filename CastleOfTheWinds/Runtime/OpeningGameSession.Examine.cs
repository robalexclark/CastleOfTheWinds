using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

public sealed record ExamineTargetView(short X, short Y);

public sealed partial class OpeningGameSession
{
    bool HasExamineTarget => Word(0x32a) == 0x1a;

    public OpeningSnapshot BeginExamine()
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput(); levels.ClearMessages();
            levels.BeginExamine(); levels.FinishItemCommandInput();
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot ResolveExamine(int x, int y)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireExamine();
            if ((uint)x >= 64 || (uint)y >= 64) throw new ArgumentOutOfRangeException(nameof(x));
            levels.ClearMessages(); levels.Examine(new((short)x, (short)y));
            levels.FinishItemCommandInput();
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot CancelExamine()
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireExamine(); levels.ClearMessages();
            levels.CancelExamine(); levels.FinishItemCommandInput();
            return SnapshotCore("");
        });
    }

    void RequireExamine()
    {
        if (!HasExamineTarget) throw new ArgumentException("No Examine target selection is pending.");
    }
}
