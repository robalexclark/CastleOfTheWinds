using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

public sealed record DisarmTargetView(short X, short Y);

public sealed partial class OpeningGameSession
{
    DisarmTargetView? disarming;

    internal void RestoreDisarmTarget()
        => disarming = Word(0x32a) == 0x35 ? new(Position.X, Position.Y) : null;

    public OpeningSnapshot BeginDisarm(int? x = null, int? y = null)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            if (Word(0x5ae) != ushort.MaxValue)
                throw new NotSupportedException("Close the merchant before disarming a trap."); // recovery-guard: e1-disarm-trap
            MapPosition? cursor = null;
            if (x.HasValue != y.HasValue) throw new ArgumentException("Supply both cursor coordinates or neither.");
            if (x is int px && y is int py)
            {
                ValidateDisarmTarget(px, py);
                cursor = new((short)px, (short)py);
            }
            levels.ClearMessages(); levels.ClearCursorClientInput();
            MapPosition target = levels.BeginDisarm(cursor);
            disarming = new(target.X, target.Y);
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot ResolveDisarm(int x, int y)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireDisarm(); ValidateDisarmTarget(x, y);
            levels.ClearMessages(); disarming = null;
            levels.DisarmTrap(new((short)x, (short)y));
            return SnapshotCore("");
        }, itemCommand: true);
    }

    public OpeningSnapshot CancelDisarm()
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireDisarm(); levels.ClearMessages();
            levels.CancelDisarm(); disarming = null;
            return SnapshotCore("");
        });
    }

    void RequireDisarm()
    {
        if (disarming is null) throw new ArgumentException("No Disarm target selection is pending.");
    }
    void ValidateDisarmTarget(int x, int y)
    {
        if ((uint)x >= world.Width || (uint)y >= world.Height) throw new ArgumentOutOfRangeException(nameof(x));
    }
}
