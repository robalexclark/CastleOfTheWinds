namespace CastleOfTheWinds.Game;

public enum MovementEntryRoute : byte { Terrain, Encounter, Stopped }

public readonly record struct MovementEntry(byte Terrain, ushort Repeat, ushort ExtraCost, bool Redraw, MovementEntryRoute Route);

public static class MovementEntryRules
{
    // Episode I 1040:019e..020a: after bounds, before terrain/encounter execution.
    public static MovementEntry Evaluate(byte terrain, ushort repeat, ushort? occupantFirstWord)
    {
        bool opened = repeat == 0 && terrain == 16;
        bool active = occupantFirstWord is > 0;
        var route = !active ? MovementEntryRoute.Terrain : repeat == 0 ? MovementEntryRoute.Encounter : MovementEntryRoute.Stopped;
        return new(opened ? (byte)17 : terrain, route == MovementEntryRoute.Stopped ? (ushort)0 : repeat,
            opened ? (ushort)50 : (ushort)0, opened, route);
    }
}
