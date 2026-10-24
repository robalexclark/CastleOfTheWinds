namespace CastleOfTheWinds.Game;

public static class EpisodeTwoLevelSelectionRules
{
    public static ushort Select(ushort mode, ReadOnlySpan<byte> thresholds, ushort level, ref uint random)
    {
        int first = 0;
        while (first < thresholds.Length && thresholds[first] == 0) first++;
        if (thresholds.IsEmpty || first == thresholds.Length || first != 0 && level < thresholds[first])
            throw new NotSupportedException("C2 level-selection table has no reachable entry.");

        uint state = random;
        ushort Next(ushort bound)
        {
            RandomStep draw = EpisodeTwoRandomRules.Next(state, bound);
            state = draw.State;
            return draw.Value;
        }

        ushort selected;
        do { selected = Next((ushort)thresholds.Length); } while (thresholds[selected] == 0);
        while (selected != 0 && level < thresholds[selected])
        {
            ushort bound = selected;
            do { selected = Next(bound); } while (thresholds[selected] == 0);
        }
        random = state;
        return (mode & 2) != 0 && selected == 0 ? (ushort)1 : selected;
    }
}
