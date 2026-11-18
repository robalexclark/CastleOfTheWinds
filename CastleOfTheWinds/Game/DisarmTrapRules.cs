namespace CastleOfTheWinds.Game;

public static class DisarmTrapRules
{
    public static bool IsTrap(byte terrain) => terrain is 0x22 or 0x3d or 0xa1;

    // Original1040:0bf2/1058:0874 searches terrain families, then directions1..8.
    public static MapPosition InitialTarget(ReadOnlySpan<byte> data, MapPosition player, MapPosition? cursor)
    {
        if (cursor is { } point && MovementRules.GetDistance(player, point) <= 1 && IsTrap(data[Cell(point)])) return point;
        foreach (byte terrain in new byte[] { 0x22, 0x3d, 0xa1 })
        for (ushort direction = 1; direction <= 8; direction++)
        {
            MapPosition candidate = MovementRules.GetDestination(direction, player)!.Value;
            int cell = Cell(candidate);
            if (data[cell] == terrain && (data[cell + 1] & 0x10) == 0) return candidate;
        }
        return player;
    }

    public static ushort? Refusal(MapPosition player, MapPosition target, byte terrain)
    {
        if (player == target) return 0x1d3;
        if (MovementRules.GetDistance(player, target) >= 2) return 0x1d1;
        return IsTrap(terrain) ? null : (ushort)0x251;
    }

    // Original0dd0 uses a word sum and unsigned JA; IDIV truncates signed dexterity toward zero.
    public static bool Succeeds(sbyte dexterity, ushort level, byte difficulty, ushort draw) =>
        unchecked((ushort)(dexterity / 2 + difficulty + level)) > draw;

    public static uint Experience(byte difficulty) => unchecked((uint)((100 - difficulty) / 25));
    public static byte ClearedTerrain(byte terrain) => terrain switch
    {
        0x22 => 1, 0x3d => 2, _ => 3
    };

    // Original0874 reads the full DS arena, including wrapped neighbor addresses at map edges.
    static int Cell(MapPosition point) => unchecked((ushort)(0xce2 + (point.Y * 64 + point.X) * 3));
}
