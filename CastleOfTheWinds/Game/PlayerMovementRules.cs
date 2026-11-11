namespace CastleOfTheWinds.Game;

public enum MovementRequestKind : byte { RedrawDoor = 1, RevealRoom, InvalidateMap, InvalidatePlayerArea, MarkNearby, TileEvent, Schedule }
public readonly record struct MovementRequest(MovementRequestKind Kind, ushort First, ushort Second = 0);
public sealed record PlayerMovement(MapPosition Current, MapPosition? Previous, ushort Elapsed, IReadOnlyList<MovementRequest> Requests);

public static class PlayerMovementRules
{
    // Episode I ordinary unoccupied movement, full-map view. Requests preserve order; callers execute reveal/visibility/tile-event/UI bodies.
    public static PlayerMovement Complete(PlayerStep step, MapPosition origin, ushort action, ushort loadFactor, ushort timeFactor, ushort timeDivisor)
    {
        if ((uint)origin.X > 63 || (uint)origin.Y > 63 || (uint)step.Destination.X > 63 || (uint)step.Destination.Y > 63)
            throw new ArgumentOutOfRangeException(nameof(step));
        if (action is not (>= 1 and <= 8 or >= 43 and <= 50)) throw new ArgumentOutOfRangeException(nameof(action));
        if (step.Route == PlayerStepRoute.Encounter) throw new NotSupportedException("Encounter completion requires the recovered combat dispatcher.");
        if (step.Route == PlayerStepRoute.Commit && timeDivisor == 0) throw new ArgumentOutOfRangeException(nameof(timeDivisor));
        var requests = new List<MovementRequest>();
        if (step.Redraw) requests.Add(new(MovementRequestKind.RedrawDoor, (ushort)step.Destination.X, (ushort)step.Destination.Y));
        if (step.Route != PlayerStepRoute.Commit) return new(origin, null, 0, requests);
        if ((step.Flags & 8) != 0)
        {
            requests.Add(new(MovementRequestKind.RevealRoom, (ushort)step.Destination.X, (ushort)step.Destination.Y));
            requests.Add(new(MovementRequestKind.InvalidateMap, step.Repeat));
        }
        requests.Add(new(MovementRequestKind.InvalidatePlayerArea, action));
        requests.Add(new(MovementRequestKind.MarkNearby, 10));
        ushort elapsed = ActionCostRules.ScaleRatio(ActionCostRules.ScalePercent((uint)(50 + step.DoorCost), loadFactor), timeFactor, timeDivisor);
        requests.Add(new(MovementRequestKind.Schedule, elapsed));
        if ((step.Flags & 1) != 0) requests.Add(new(MovementRequestKind.TileEvent, 0));
        return new(step.Destination, origin, elapsed, requests);
    }
}
