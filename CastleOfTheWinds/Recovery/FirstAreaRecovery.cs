using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public sealed record RecoveredFixedArea(short Width, short Height, MapPosition Start, byte[] Map, byte[] Metadata, SceneObject[] Objects);

public static class FirstAreaRecovery
{
    // Episode I 10d0:0000, after the loader's complete map/object-table clear.
    public static RecoveredFixedArea Read(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("First-area offsets require the supplied episode-one executable.");
        var source = image.Data(image.Segments[26]);
        var metadata = image.Data(image.Segments[10]).AsSpan(0x63 + 36, 36).ToArray();
        var map = new byte[0x3000];
        for (int i = 0; i < 0xa00; i++) { map[i * 3] = source[0x119 + i]; map[i * 3 + 1] = 6; }
        var objects = new SceneObject[8];
        for (byte index = 1; index <= 8; index++)
        {
            int entry = 0xb1 + (index - 1) * 13;
            var position = new MapPosition(source[entry + 1], source[entry]);
            int tile = (position.Y * 64 + position.X) * 3;
            source.AsSpan(entry + 2, 3).CopyTo(map.AsSpan(tile)); map[tile + 2] = index;
            objects[index - 1] = new(index, position, source.AsSpan(entry + 5, 8).ToArray());
        }
        return new(metadata[11], metadata[10], new(metadata[13], metadata[12]), map, metadata, objects);
    }
}
