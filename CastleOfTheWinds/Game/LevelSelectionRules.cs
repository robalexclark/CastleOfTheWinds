namespace CastleOfTheWinds.Game;

public static class LevelSelectionRules
{
    // Native1070:2a26; reroll zero thresholds, narrowing the random bound until the level admits a choice.
    public static ushort Select(ushort mode, ushort level, ReadOnlySpan<byte> thresholds, ref uint random)
    {
        int first = 0; while (first < thresholds.Length && thresholds[first] == 0) first++;
        if (thresholds.Length > ushort.MaxValue || first == thresholds.Length || first != 0 && level < thresholds[first])
            throw new ArgumentException("Selection table cannot reach an admitted choice.", nameof(thresholds));
        ushort selected;
        do { selected = Next(ref random, (ushort)thresholds.Length); } while (thresholds[selected] == 0);
        while (selected != 0 && level < thresholds[selected])
        {
            ushort bound = selected;
            do { selected = Next(ref random, bound); } while (thresholds[selected] == 0);
        }
        return (mode & 2) != 0 && selected == 0 ? (ushort)1 : selected;
    }
    static ushort Next(ref uint random, ushort bound) { var step = OriginalRandomRules.Next(random, bound); random = step.State; return step.Value; }
}
