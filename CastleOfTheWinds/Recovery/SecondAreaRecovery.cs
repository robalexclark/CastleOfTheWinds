using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public sealed record GroundItem(MapPosition Position, ShopItemRequest Request);
public sealed record CreatureSpawn(MapPosition Position, byte Group, byte Species);
public sealed record RecoveredEncounterArea(short Width, short Height, MapPosition Start, byte[] Map, SceneObject[] Objects, GroundItem[] Items, CreatureSpawn[] Creatures);

public static class SecondAreaRecovery
{
    // Episode I 10d8:0000 static constructor inputs; runtime factories supply items/entities and RNG.
    public static RecoveredEncounterArea Read(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0") throw new InvalidDataException("Second-area offsets require the supplied episode-one executable.");
        var source = image.Data(image.Segments[27]); var metadata = image.Data(image.Segments[10]).AsSpan(0x63 + 72, 36);
        var map = new byte[0x3000]; for (int i = 0; i < 0xa00; i++) map[i * 3] = source[0x1ce + i];
        int entry = 0xbf6; var position = new MapPosition(source[entry + 1], source[entry]);
        source.AsSpan(entry + 2, 3).CopyTo(map.AsSpan((position.Y * 64 + position.X) * 3)); map[(position.Y * 64 + position.X) * 3 + 2] = 1;
        var obj = new SceneObject(1, position, source.AsSpan(entry + 5, 8).ToArray());
        int itemCount = ItemCount(source, 0xbce), creatureCount = ItemCount(source, 0xbd0);
        if (itemCount > 4 || creatureCount > 4) throw new InvalidDataException("Original fixed-area tables exceed their recovered bounds.");
        var items = Enumerable.Range(0, itemCount).Select(i =>
        {
            int offset = 0xbd2 + i * 5;
            return new GroundItem(new(source[offset + 4], source[offset + 3]), new(1, source[offset + 1], source[offset], source[offset + 2]));
        }).ToArray();
        var creatures = Enumerable.Range(0, creatureCount).Select(i =>
        {
            int offset = 0xbe6 + i * 4;
            return new CreatureSpawn(new(source[offset + 3], source[offset + 2]), source[offset], source[offset + 1]);
        }).ToArray();
        return new(metadata[11], metadata[10], new(metadata[13], metadata[12]), map, [obj], items, creatures);
    }
    static ushort ItemCount(ReadOnlySpan<byte> data, int offset) => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
