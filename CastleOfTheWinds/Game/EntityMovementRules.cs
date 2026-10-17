namespace CastleOfTheWinds.Game;

public readonly record struct EntityPursuit(MapPosition? Destination, byte RememberedY, bool DelayRequired);

public readonly record struct EntityDoorChange(byte Terrain, byte Flags, byte ObjectIndex, uint Clock, bool Redraw, ushort? Message);

public static class EntityMovementRules
{
    // Native1090:17c6 tries straight, alternating sides, then the opposite direction; no RNG is consumed.
    public static MapPosition? FollowDirection(MapPosition origin, byte direction, Func<MapPosition, bool> canEnter)
    {
        if (direction > 7) throw new ArgumentOutOfRangeException(nameof(direction));
        ArgumentNullException.ThrowIfNull(canEnter);
        ReadOnlySpan<int> turns = [0, 1, -1, 2, -2, 3, -3, -4];
        foreach (int turn in turns)
        {
            var point = MovementRules.GetDestination((ushort)((direction + turn + 8) % 8 + 1), origin)!.Value;
            if (canEnter(point)) return point;
        }
        return null;
    }

    // Episode I 1090:18fe closed-door branch; this action leaves the entity in place.
    public static EntityDoorChange ChangeClosedDoor(byte flags, byte objectIndex, ushort traits, uint clock,
        byte costFactor, byte costDivisor, bool visible)
    {
        bool opens = (traits & 2) != 0;
        ushort cost = ActionCostRules.ScaleEntity(50, costFactor, costDivisor);
        return new(opens ? (byte)17 : (byte)42, flags, objectIndex, unchecked(clock + cost), true,
            visible ? (opens ? (ushort)0x33e : (ushort)0x33f) : null);
    }

    // Episode I 1090:1b1a; species trait word is CS:00c9 + type*18.
    public static bool CanEnter(MapPosition candidate, short width, short height, MapPosition player,
        byte terrain, byte definitionFlags, ushort? occupantFirstWord, ushort traits, byte originTerrain, ushort mode)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(width));
        if (player.X < 0 || player.X >= width || player.Y < 0 || player.Y >= height)
            throw new ArgumentOutOfRangeException(nameof(player));
        if (candidate.X < 0 || candidate.X >= width || candidate.Y < 0 || candidate.Y >= height || candidate == player || occupantFirstWord is > 0)
            return false;
        if (terrain == 16 && (traits & 6) != 0) return true;
        if (terrain == 25 && (traits & 64) != 0) return true;
        bool special = terrain is 0 or 9 or >= 38 and <= 41 or >= 65 and <= 68 or >= 93 and <= 96;
        if (special && (traits & 32) != 0 && (originTerrain == 0 || mode is 0 or 1)) return true;
        return (definitionFlags & 128) != 0;
    }

    // Episode I 1090:15d4. Repeated candidate checks are intentional.
    public static EntityPursuit ChooseStep(MapPosition origin, MapPosition target, byte rememberedY, Func<MapPosition, bool> canEnter)
    {
        ArgumentNullException.ThrowIfNull(canEnter);
        if (origin.X is < 0 or > 255 || origin.Y is < 0 or > 255) throw new ArgumentOutOfRangeException(nameof(origin));
        foreach (var candidate in Candidates(origin, target))
            if (canEnter(candidate)) return new(candidate, rememberedY, false);
        return new(null, 255, true);
    }

    static IEnumerable<MapPosition> Candidates(MapPosition origin, MapPosition target)
    {
        int dx = unchecked((short)(target.X - origin.X)), dy = unchecked((short)(target.Y - origin.Y));
        int sx = Math.Sign(dx), sy = Math.Sign(dy);
        MapPosition Step(int x, int y) => new((short)(origin.X + x), (short)(origin.Y + y));
        if (dx != 0 && dy != 0) yield return Step(sx, sy);
        if (dy != 0) yield return Step(0, sy);
        if (dx != 0) yield return Step(sx, 0);
        if (dy != 0)
        {
            int side = dx < 0 ? -1 : 1;
            yield return Step(side, sy);
            yield return Step(-side, sy);
        }
        if (dx != 0)
        {
            int side = dy < 0 ? -1 : 1;
            yield return Step(sx, side);
            yield return Step(sx, -side);
        }
    }
}
