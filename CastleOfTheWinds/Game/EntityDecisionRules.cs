namespace CastleOfTheWinds.Game;

public enum EntityActionRoutine : ushort
{
    InlineWait = 0,
    ScaleDelay = 0x1140,
    RandomStep = 0x14b2,
    Hold = 0x153c,
    PursuePlayer = 0x1564,
    PursueStoredPosition = 0x1590,
    Routine17c6 = 0x17c6,
    Routine1e62 = 0x1e62,
    AdjacentAction = 0x1fd8
}

public readonly record struct EntityDecision(EntityActionRoutine Routine, byte Flags11, bool RandomRequested, bool SynchronizeClock);

public readonly record struct AdjacentActionStep(byte Index, bool HasAction, bool Last, ushort Repeat);

public static class EntityDecisionRules
{
    // Episode I 1090:1fd8. Read current entity bytes again before each action.
    public static AdjacentActionStep NextAdjacentAction(byte entries, byte index, byte remaining)
    {
        if (remaining == 0) return new(index, false, false, 0);
        byte next = unchecked((byte)(index + 1));
        if (next == entries) next = 0;
        return new(next, true, remaining == 1, 0);
    }

    // Episode I 1090:09ab..0a7b, after activation/distance/scheduling checks.
    public static EntityDecision Choose(byte flags10, byte flags11, ushort distance, bool visible, bool capable,
        byte rememberedY, byte marker21, byte cellFlags, ushort randomResult)
    {
        EntityDecision Result(EntityActionRoutine routine, bool random = false) =>
            new(routine, flags11, random, routine == EntityActionRoutine.InlineWait);
        if ((flags10 & 2) != 0)
        {
            if ((flags10 & 0x20) != 0) return Result(EntityActionRoutine.RandomStep);
            if ((flags10 & 4) == 0) return Result(EntityActionRoutine.InlineWait);
            if ((flags10 & 0x10) != 0) return Result(EntityActionRoutine.Hold);
            if (distance >= 2)
            {
                if (visible)
                {
                    if (capable && randomResult == 1) return Result(EntityActionRoutine.Routine1e62, true);
                    return Result(EntityActionRoutine.PursuePlayer, capable);
                }
                if (rememberedY != 255) return Result(EntityActionRoutine.PursueStoredPosition);
                return Result(marker21 == 255 || (cellFlags & 0x20) != 0
                    ? EntityActionRoutine.RandomStep : EntityActionRoutine.Routine17c6);
            }
        }
        if (distance == 1 && (flags11 & 4) != 0)
            return new(EntityActionRoutine.ScaleDelay, (byte)(flags11 & ~4), false, false);
        return Result(distance < 2 ? EntityActionRoutine.AdjacentAction : EntityActionRoutine.InlineWait);
    }
}
