using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoLevelCacheRecovery
{
    // shortcut: C2 imported cache covers unoccupied levels only; upgrade when native actor-cache replay is recovered.
    public static byte[] EncodeUnoccupied(RecoveredEpisodeTwoStartWorld world)
    {
        byte[] source = world.Player.Data;
        var data = new byte[source.Length];
        source.AsSpan(0x3D0A, 4).CopyTo(data.AsSpan(0x3CFA));
        source.AsSpan(0x4EE6, 10).CopyTo(data.AsSpan(0x4DE0));
        source.AsSpan(0x425A, 2).CopyTo(data.AsSpan(0x4154));
        source.AsSpan(0x0CF2, 0x3000).CopyTo(data.AsSpan(0x0CE2));
        source.AsSpan(0x4A66, 512).CopyTo(data.AsSpan(0x4960));
        return LevelStorage.EncodeUnoccupied(data, world.MapObjects,
            index => world.ObjectHandles[index],
            handle => world.Player.Items.TryGetValue(handle, out byte[]? record)
                ? record
                : throw new InvalidDataException($"C2 level cache handle {handle:x4} is unresolved."));
    }
}
