using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class SpecialRoomBuilder
{
    // Native1050:1f42; temporary Win16 copy handles are outside this terrain/object composition boundary.
    public static (MapPosition Origin, short Width, short Height)? TryPlace(NeImage image, byte[] data, bool lit, int definition,
        Func<(byte Index, byte[] Record)> allocate, Func<MapPosition, byte, byte> createTrap, ref uint random)
    {
        if (data.Length != 65536 || definition is < -1 or >= 23) throw new ArgumentException("Expected original data and a recovered special-room definition."); // recovery-guard: e1-level-cache-transition
        int metadata = 0x3d88 + ItemStore.Word(data, 0x96) * 36;
        if (metadata + 2 > data.Length) throw new ArgumentException("Invalid level metadata."); // recovery-guard: e1-level-cache-transition
        ushort level = ItemStore.Word(data, 0x96);
        if (definition >= 18 && !(((level is 6 or 17) && definition == 18) || (level == 15 && definition == 22)))
            throw new NotSupportedException("This fixed-room definition is not recovered for the current level."); // recovery-guard: e1-level-cache-transition
        uint state = random;
        if (definition == -1)
        {
            ushort bound = Math.Min(unchecked((ushort)(ItemStore.Word(data, metadata) * 2)), (ushort)18);
            var step = OriginalRandomRules.Next(state, bound); state = step.State; definition = step.Value;
        }
        byte[] spec = SpecialRoomRecovery.ReadDefinition(image, definition), shape = SpecialRoomRecovery.ReadShape(image, spec[0]);
        short width = shape[1], height = shape[0], mapWidth = (short)ItemStore.Word(data, 0x482), mapHeight = (short)ItemStore.Word(data, 0x480);
        var origin = DungeonRoomRules.TryPlace(data.AsSpan(0xce2, mapHeight * 192), mapWidth, mapHeight, width, height, ref state);
        if (origin is not MapPosition point) { random = state; return null; }
        byte[] graphics = image.Data(image.Segments[20]);
        SpecialRoomRules.Apply(data, graphics, point, shape, spec, lit, allocate, ref state);
        DungeonCorridorRules.ConnectRoom(data, graphics, point, width, height, shape, createTrap, ref state);
        DungeonCorridorRules.FromRoom(data, graphics, point, width, height, 4, shape, createTrap, ref state);
        random = state; return (point, width, height);
    }
}
