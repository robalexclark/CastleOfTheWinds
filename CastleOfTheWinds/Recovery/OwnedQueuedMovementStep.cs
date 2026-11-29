namespace CastleOfTheWinds.Runtime;

public sealed partial class OpeningGameSession
{
    internal OpeningSnapshot RunOwnedQueuedMovement(ushort action)
    {
        lock (gate) return AtomicCommand(() => StartInputAction(action), itemCommand: true);
    }
}
