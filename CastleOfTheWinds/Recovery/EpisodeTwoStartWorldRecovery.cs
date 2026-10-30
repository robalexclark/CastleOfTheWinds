using System.Buffers.Binary;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public sealed record RecoveredEpisodeTwoStartWorld(RecoveredEpisodeTwoNewPlayer Player,
    short Width, short Height, MapPosition Start, IReadOnlyDictionary<byte, byte[]> MapObjects,
    IReadOnlyDictionary<byte, ushort> ObjectHandles,
    IReadOnlyDictionary<ushort, byte[]>? SavedLevelCaches = null);

public static class EpisodeTwoStartWorldRecovery
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";

    public static RecoveredEpisodeTwoStartWorld Create(NeImage image, ReadOnlySpan<byte> attributes)
    {
        if (image.Sha256 != SourceHash)
            throw new InvalidDataException("Episode Two new-game world initialization is established only for the supplied executable.");

        return Create(image, EpisodeTwoNewPlayerRecovery.Create(image, attributes));
    }

    public static RecoveredEpisodeTwoStartWorld Create(NeImage image, RecoveredEpisodeTwoNewPlayer player)
    {
        if (image.Sha256 != SourceHash)
            throw new InvalidDataException("Episode Two new-game world initialization is established only for the supplied executable.");
        ArgumentNullException.ThrowIfNull(player);
        if (player.Data.Length != 65536 || Word(player.Data, 0x4EF0) != player.PlayerHandle ||
            player.PlayerHandle == 0 || !player.Items.ContainsKey(player.PlayerHandle))
            throw new InvalidDataException("Episode Two start world requires a recovered player inventory root.");

        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 0);
        byte[] data = player.Data;
        image.Data(image.Segments[7]).AsSpan(0x9B, 0x3F0).CopyTo(data.AsSpan(0x3D96));
        area.Map.CopyTo(data, 0x0CF2);
        Write(data, 0x0096, 0);
        Write(data, 0x0388, area.Height);
        Write(data, 0x038A, area.Width);
        data.AsSpan(0x4A66, 512).Clear();
        data[0x4E24] = data[0x4E22]; data[0x4E25] = data[0x4E23];
        data[0x4E22] = checked((byte)area.Start.Y); data[0x4E23] = checked((byte)area.Start.X);

        var objects = area.Objects.ToDictionary(item => item.Index, item => item.State.ToArray());
        var handles = new Dictionary<byte, ushort>(area.Objects.Length);
        foreach (SceneObject item in area.Objects)
        {
            ushort handle = checked((ushort)(player.PlayerHandle + (player.Items.Count + item.Index - 1) * 2));
            handles.Add(item.Index, handle);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4A66 + item.Index * 2), handle);
        }
        return new(player, area.Width, area.Height, area.Start, objects, handles);
    }

    static void Write(Span<byte> data, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], checked((ushort)value));

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
