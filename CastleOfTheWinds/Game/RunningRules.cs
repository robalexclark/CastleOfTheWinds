namespace CastleOfTheWinds.Game;

public readonly record struct RunningDecision(bool CommitAllowed, ushort Repeat);

public static class RunningRules
{
    // Episode I 1040:027f..02e2; only after terrain entry succeeds.
    public static RunningDecision Evaluate(byte terrain, byte category, byte destinationFlags, byte originFlags,
        ushort repeat, ushort rawMode, ushort rawOption, ushort? objectSecondWord)
    {
        if (repeat == 0) return new(true, 0);
        if ((category == 11 && (destinationFlags & 0x10) == 0) ||
            (rawMode == 0 && (destinationFlags & 0x20) != 0 && (originFlags & 0x20) == 0))
            return new(false, 0);
        bool specialTerrain = terrain is 34 or 61 && (destinationFlags & 0x10) != 0;
        bool stopAfterStep = (!specialTerrain && category != 0) || objectSecondWord is > 0 ||
            ((destinationFlags & 0x20) == 0 && (originFlags & 0x20) != 0);
        return new(true, rawOption != 0 && stopAfterStep ? (ushort)0 : repeat);
    }
}
