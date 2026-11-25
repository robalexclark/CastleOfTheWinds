using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

public sealed record DoorTargetView(ushort Action, short X, short Y);

public sealed record ExamineTargetView(short X, short Y);
public sealed record TargetCursorView(ushort Left, ushort Top, short? ClientX, short? ClientY);

public sealed partial class OpeningGameSession
{
    bool HasDoorTarget => Word(0x32a) is 11 or 22;
    bool HasExamineTarget => Word(0x32a) == 0x1a;

    public OpeningSnapshot BeginExamine()
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput(); levels.ClearMessages(); levels.ClearCursorClientInput();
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

    public OpeningSnapshot MoveTargetCursor(ushort action, short clientX, short clientY)
    {
        lock (gate)
        {
            if (Data[0x4eb6] is 4 or 5 or 6)
                throw new NotSupportedException("Native terminal phase does not accept target-pointer commands."); // recovery-guard: e1-run-scroll-paint
            if (!HasDoorTarget && !HasExamineTarget && disarming is null && casting is not { Phase: "target" })
                throw new ArgumentException("No target selection is pending.");
            if (action is not (>= 0x0d and <= 0x14 or 0x1b or 0x1a or 11 or 22 or 21)) throw new ArgumentOutOfRangeException(nameof(action));
            if (action is 11 or 22 && (!HasDoorTarget || Word(0x32a) != action)) throw new ArgumentException("Confirm the owning door command.");
            if (action == 21 && !HasDoorTarget && !HasExamineTarget) throw new ArgumentException("Use the owning target's cancellation command.");
            if (action == 0x1a && !HasExamineTarget) throw new ArgumentException("Examine confirmation requires its pending target.");
            return DispatchCursorInput(action, new(clientX, clientY));
        }
    }

    internal OpeningSnapshot DispatchCursorInput(ushort action, MapPosition client)
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (action is not (>= 0x0b and <= 0x17 or 0x1b or 0x1a)) throw new ArgumentOutOfRangeException(nameof(action));
            if (levels.HasSpellChoice || running is not null || HasBlockingStory || partOneEndingPhase is not null)
                throw new NotSupportedException("Finish the owning callback before changing the native1040:0eb2 target pointer."); // recovery-guard: e1-sort-pack
            levels.SetExamineClientInput(client); levels.ClearMessages();
            return StartInputAction(action);
        }, itemCommand: true);
    }

    void RequireExamine()
    {
        if (!HasExamineTarget) throw new ArgumentException("No Examine target selection is pending.");
        if (levels.HasSpellChoice || running is not null)
            throw new NotSupportedException("Finish the owning command or spell choice before selecting an Examine target."); // recovery-guard: e1-examine
    }
}
