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
            return StartInputAction(0x19);
        }, itemCommand:true);
    }

    public OpeningSnapshot ResolveExamine(int x, int y)
    {
        if ((uint)x >= 64 || (uint)y >= 64) throw new ArgumentOutOfRangeException(nameof(x));
        lock (gate) return ResolveExamineClient(unchecked((short)((x-Word(0x3d84))*32+16)),
            unchecked((short)((y-Word(0x4be8))*32+16)));
    }

    internal OpeningSnapshot ResolveExamineClient(short x, short y)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireExamine(); levels.ClearMessages();
            levels.SetExamineClientInput(new(x,y));
            return StartInputAction(0x1a);
        }, itemCommand:true);
    }

    // Legacy native regressions supply map coordinates at the0066 boundary, without a window host.
    internal OpeningSnapshot ResolveExamineMapComponent(int x, int y)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireExamine();
            if ((uint)x >= 64 || (uint)y >= 64) throw new ArgumentOutOfRangeException(nameof(x));
            levels.ClearMessages(); levels.Examine(new((short)x,(short)y)); levels.FinishItemCommandInput();
            return SnapshotCore("");
        }, itemCommand:true);
    }

    public OpeningSnapshot CancelExamine()
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireExamine(); levels.ClearMessages();
            return StartInputAction(0x15);
        }, itemCommand:true);
    }

    void ClearCanceledTargetView()
    {
        disarming = null;
        if (casting is { Phase:"target" } target)
        {
            completedTargetCast=target.Id; completedTargetPosition=null; casting=null;
        }
    }

    void RequireExamine()
    {
        if (!HasExamineTarget) throw new ArgumentException("No Examine target selection is pending.");
        if (levels.HasSpellChoice || running is not null)
            throw new NotSupportedException("Finish the owning command or spell choice before selecting an Examine target."); // recovery-guard: e1-examine
    }
}
