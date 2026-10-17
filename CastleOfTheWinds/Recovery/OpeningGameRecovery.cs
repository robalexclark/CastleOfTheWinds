using System.Buffers.Binary;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public sealed record RecoveredOpeningGame(RecoveredStartingPlayer Player, short Width, short Height, IReadOnlyDictionary<byte, byte[]> MapObjects);

public static class OpeningGameRecovery
{
    // Opening level zero with a full-map viewport. Native graphics handles are replaced by resource references in the renderer.
    public static RecoveredOpeningGame Create(NeImage image, ReadOnlySpan<byte> attributes)
    {
        var player = StartingPlayerRecovery.Create(image, attributes);
        var scene = OpeningSceneRecovery.Read(image); var data = player.Data;
        image.Data(image.Segments[10]).AsSpan(0x63, 0x318).CopyTo(data.AsSpan(0x3d86));
        var map = data.AsSpan(0xce2, 64 * 64 * 3); map.Clear();
        for (int offset = 1; offset < scene.Height * 64 * 3; offset += 3) map[offset] = 6;
        for (int y = 0; y < scene.Height; y++)
        for (int x = 0; x < scene.Width; x++)
        {
            var cell = scene.Cells[y * scene.Width + x]; int offset = (y * 64 + x) * 3;
            map[offset] = cell.Terrain; map[offset + 1] = cell.Flags; map[offset + 2] = cell.ObjectIndex;
        }
        var graphics = image.Data(image.Segments[20]);
        int descriptors = BinaryPrimitives.ReadUInt16LittleEndian(graphics.AsSpan(0xb1));
        for (int i = 0; i < 16; i++) data[0x409e + i] = graphics[descriptors + i * 3];
        foreach (var entry in new (int Offset, ushort Value)[] { (0x96, 0), (0x480, (ushort)scene.Height), (0x482, (ushort)scene.Width),
            (0x495e, (ushort)scene.Width), (0x4d68, (ushort)scene.Height), (0x3d84, 0), (0x4be8, 0), (0x4dde, (ushort)scene.Width),
            (0x3cf6, (ushort)scene.Height), (0x336, 0), (0x334, 0), (0x33a, 0), (0x338, 0) })
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(entry.Offset), entry.Value);
        data[0x4d1e] = data[0x4d1c]; data[0x4d1f] = data[0x4d1d];
        data[0x4d1c] = (byte)scene.Start.Y; data[0x4d1d] = (byte)scene.Start.X;
        return new(player with { StatusRefreshes = player.StatusRefreshes.Concat(new byte[] { 4 }).ToArray() }, scene.Width, scene.Height,
            scene.Objects.ToDictionary(obj => obj.Index, obj => obj.State.ToArray()));
    }
}
