namespace CastleOfTheWinds.Game;

public readonly record struct PlayerDoorResult(byte Terrain, ushort? Message, ushort Elapsed);

public static class PlayerDoorRules
{
    public static PlayerDoorResult Apply(ushort action, MapPosition player, MapPosition target, byte terrain,
        byte category, ushort objectActor, ushort objectContents)
    {
        if (action is not (11 or 22 or 24)) throw new ArgumentOutOfRangeException(nameof(action));
        if (player.X < 0 || player.Y < 0 || target.X < 0 || target.Y < 0)
            throw new ArgumentOutOfRangeException(nameof(target));
        if (action is 22 or 24 && target == player) return new(terrain, 0x1d3, 0);
        if (Math.Abs(target.X - player.X) >= 2 || Math.Abs(target.Y - player.Y) >= 2)
            return new(terrain, 0x1d1, 0);
        if (action == 24)
        {
            if (terrain is not (0x10 or 0x11)) return new(terrain, 0x1d6, 0);
            if (objectActor != 0) return new(terrain, 0x1d4, 0);
            return new((byte)(terrain == 0x10 ? 0x11 : 0x10), null, 50);
        }
        if (action == 11)
        {
            if (terrain != 0x10) return new(terrain, category == 6 || category is > 0x28 and < 0x2d ? (ushort)0x401 : (ushort)0x1d2, 0);
            return new(0x11, null, 50);
        }
        if (terrain != 0x11) return new(terrain, 0x1d5, 0);
        if (objectActor != 0) return new(terrain, 0x1d4, 0);
        if (objectContents != 0) return new(terrain, 0x1df, 0);
        return new(0x10, null, 50);
    }
}
