using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class SpecialRoomBuilder
{
    // Native1050:1f42; temporary Win16 copy handles are outside this terrain/object composition boundary.
    public static (MapPosition Origin, short Width, short Height)? TryPlace(NeImage image, byte[] data, bool lit, int definition, int availableObjectSlots,
        Func<(byte Index, byte[] Record)> allocate, Func<MapPosition, byte, byte> createTrap, ref uint random)
    {
        if (data.Length != 65536 || definition is < -1 or >= 23) throw new ArgumentException("Expected original data and a recovered special-room definition."); // recovery-guard: e1-level-cache-transition
        int metadata = 0x3d88 + ItemStore.Word(data, 0x96) * 36;
        if (metadata + 2 > data.Length) throw new ArgumentException("Invalid level metadata."); // recovery-guard: e1-level-cache-transition
        if ((uint)availableObjectSlots > 255) throw new ArgumentOutOfRangeException(nameof(availableObjectSlots)); // recovery-guard: e1-level-cache-transition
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
        int events = 0;
        for (int entry = 1; entry < 25; entry += 6)
            if (spec[entry] != 255 && (spec[entry + 3] != 0 || ItemStore.Word(spec, entry + 4) != 0)) events++;
        if (events > availableObjectSlots)
            throw new NotSupportedException("Native1088:0000 special-room event-slot exhaustion requires its caller pointer provenance."); // recovery-guard: e1-level-cache-transition
        bool existingFloor = false;
        for (int y = 0; y < mapHeight && !existingFloor; y++)
            for (int x = 0; x < mapWidth; x++)
                if (data[0xce2 + (y * 64 + x) * 3] == 1) { existingFloor = true; break; }
        if (!existingFloor)
            throw new NotSupportedException("Native1050:16ea no-floor connection requires its uninitialized caller-stack coordinate."); // recovery-guard: e1-level-cache-transition
        byte[] graphics = image.Data(image.Segments[20]);
        SpecialRoomRules.Apply(data, graphics, point, shape, spec, lit, allocate, ref state);
        DungeonCorridorRules.ConnectRoom(data, graphics, point, width, height, shape, createTrap, ref state);
        DungeonCorridorRules.FromRoom(data, graphics, point, width, height, 4, shape, createTrap, ref state);
        random = state; return (point, width, height);
    }
}
