namespace CastleOfTheWinds.Game;

public enum PlayerStepRoute : byte { Commit, Encounter, Stopped }
public readonly record struct PlayerStep(MapPosition Destination, byte Terrain, byte Flags, byte ObjectIndex,
    ushort Repeat, ushort DoorCost, bool Redraw, PlayerStepRoute Route);

public static class PlayerStepRules
{
    // Episode I 1040:0000 ordinary direction path, through entry/running gates; commit/combat follow separately.
    public static PlayerStep Evaluate(ushort action, MapPosition origin, short width, short height,
        byte terrain, byte flags, byte objectIndex, ushort? occupant, ushort? objectSecondWord, byte originFlags,
        ushort repeat, ushort mode, ushort option, ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> categories,
        ReadOnlySpan<byte> dynamicAppearances)
    {
        if (action is not (>= 1 and <= 8 or >= 43 and <= 50)) throw new ArgumentOutOfRangeException(nameof(action));
        if (width > 64 || height > 64) throw new ArgumentOutOfRangeException(nameof(width));
        if (definitions.Length < 132 || categories.Length < 132 || dynamicAppearances.Length < 132 || terrain >= definitions.Length || terrain >= categories.Length || terrain >= dynamicAppearances.Length)
            throw new ArgumentException("Expected episode-one terrain definitions and appearance state.");
        if ((objectIndex == 0 && (occupant is not null || objectSecondWord is not null)) || (objectIndex != 0 && occupant is null))
            throw new ArgumentException("Object index and resolved object state must agree.", nameof(objectIndex));
        var target = MovementRules.GetBoundedDestination(action, origin, width, height, repeat)!.Value;
        var entry = MovementEntryRules.Evaluate(terrain, target.Repeat, occupant);
        PlayerStepRoute route;
        ushort nextRepeat = entry.Repeat;
        if (entry.Route == MovementEntryRoute.Encounter) route = PlayerStepRoute.Encounter;
        else if (entry.Route == MovementEntryRoute.Stopped) route = PlayerStepRoute.Stopped;
        else if (!TerrainRules.CanEnter(1, entry.Terrain, definitions[entry.Terrain], dynamicAppearances[entry.Terrain], objectIndex))
        { route = PlayerStepRoute.Stopped; nextRepeat = 0; }
        else
        {
            var running = RunningRules.Evaluate(entry.Terrain, categories[entry.Terrain], flags, originFlags,
                nextRepeat, mode, option, objectSecondWord);
            nextRepeat = running.Repeat;
            route = running.CommitAllowed ? PlayerStepRoute.Commit : PlayerStepRoute.Stopped;
        }
        return new(target.Position, entry.Terrain, flags, objectIndex, nextRepeat, entry.ExtraCost, entry.Redraw, route);
    }
}
