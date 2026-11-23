namespace CastleOfTheWinds.Game;

public static class CursorProjectionRules
{
    // Native1058:0066 uses signed client bounds, then wraps the viewport addition to16 bits.
    public static MapPosition? FromClient(short x, short y, ushort width, ushort height, ushort left, ushort top)
    {
        if (x < 0 || y < 0 || x >= unchecked((short)width) || y >= unchecked((short)height)) return null;
        return new(unchecked((short)(x / 32 + left)), unchecked((short)(y / 32 + top)));
    }
}
