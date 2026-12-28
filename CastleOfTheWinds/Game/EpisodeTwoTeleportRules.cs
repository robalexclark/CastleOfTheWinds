using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoTeleportRules
{
    public static void Apply(byte[] data, byte[] tileDefinitions, IReadOnlyList<byte> tileCategories,
        byte[] tileRevealMarkers,
        IReadOnlyDictionary<byte, byte[]> mapObjects, ref uint random)
    {
        if (data.Length != 65536 || tileDefinitions.Length < 256 || tileCategories.Count < 256 || tileRevealMarkers.Length < 256 ||
            mapObjects is null || (Word(data, 0x0096), Word(data, 0x0388), Word(data, 0x038A)) is not
                ((2, 25, 25) or (3, 48, 48) or (4, 56, 56) or (>= 5 and <= 27, 64, 64)))
            throw new NotSupportedException("C2 Teleport requires a complete dungeon map."); // recovery-guard: e2-actor-scheduler
        int originX = data[0x4E23], originY = data[0x4E22];
        int width = Word(data, 0x038A), height = Word(data, 0x0388);
        uint state = random;
        (int X, int Y) destination = FindDestination(data, tileDefinitions, tileCategories, mapObjects,
            originX, originY, ref state, generatedDungeon: Word(data, 0x96) >= 3, itemEffect: true);
        EpisodeTwoPhaseDoorRules.Relocate(data, destination.X, destination.Y, width, height,
            $"C2 Teleport into a room event at ({destination.X},{destination.Y}) is not recovered.",
            () => RoomRevealRules.Reveal(data.AsSpan(0x0CF2, height * 64 * 3), width, height,
                new MapPosition((short)destination.X, (short)destination.Y), tileRevealMarkers, tileDefinitions),
            forceRoomViewport: true, allowUninitializedViewport: Word(data, 0x96) >= 3 &&
                Word(data, 0x4A64) == 0 && Word(data, 0x4E6E) == 0 && Word(data, 0x3D92) == 0 &&
                Word(data, 0x4CEE) == 0 && Word(data, 0x4EE4) == 0 && Word(data, 0x3D06) == 0);
        random = state;
        return;

    }

    internal static (int X, int Y) FindDestination(byte[] data, byte[] tileDefinitions, IReadOnlyList<byte> tileCategories,
        IReadOnlyDictionary<byte, byte[]> mapObjects, int originX, int originY, ref uint random,
        bool generatedDungeon = false, bool allowThiefEscape = false, bool itemEffect = false)
    {
        ushort level = Word(data, 0x0096);
        bool supportedDungeon = itemEffect && level is >= 3 and <= 27 || level is >= 3 and <= 5 or 27 || level is 8 or 13 && data[0x4fce] == 0 ||
            (level == 14 || level is 7 or 10 && data[0x4fce] == 0) &&
            allowThiefEscape;
        int width = Word(data, 0x038A), height = Word(data, 0x0388);
        if (data.Length != 65536 || tileDefinitions.Length < 256 || tileCategories.Count < 256 || mapObjects is null ||
            (generatedDungeon ? !supportedDungeon || width is < 1 or > 64 || height is < 1 or > 64 :
             level != 2 || width != 25 || height != 25))
            throw new NotSupportedException("C2 random relocation is recovered only for complete level-two or generated dungeon maps.");
        if ((uint)originX >= width || (uint)originY >= height)
            throw new NotSupportedException("C2 random relocation from outside the recovered map is not supported.");
        uint state = random;
        (int X, int Y) destination = default;
        bool found = false;
        for (int attempt = 0; attempt < 9; attempt++)
        {
            if (!Find(13))
            {
                if (!Find(0)) throw new NotSupportedException("C2 random relocation has no recovered open destination.");
                break;
            }
            if (Math.Max(Math.Abs(destination.X - originX), Math.Abs(destination.Y - originY)) > 10) break;
        }
        if (!found) throw new NotSupportedException("C2 random relocation has no recovered open destination.");
        random = state;
        return destination;

        bool Find(int mode)
        {
            int y = Next((ushort)height), x = Next((ushort)width);
            for (int scanned = 0; scanned < width * height; scanned++)
            {
                int cell = Cell(x, y);
                byte tile = data[cell], objectIndex = data[cell + 2];
                if (TerrainRules.CanEnter(2, tile, tileDefinitions[tile], data[0x411F + tile], objectIndex) &&
                    ((mode & 1) == 0 || objectIndex == 0 || HasNoNativeObject(objectIndex)) &&
                    ((mode & 8) == 0 || tileCategories[tile] != 11) &&
                    ((mode & 4) == 0 || x != originX || y != originY))
                {
                    destination = (x, y);
                    found = true;
                    return true;
                }
                if (++x == width) { x = 0; if (++y == height) y = 0; }
            }
            return false;
        }

        bool HasNoNativeObject(byte objectIndex)
        {
            if (!mapObjects.TryGetValue(objectIndex, out byte[]? record) || record.Length < 4)
                throw new InvalidDataException("C2 Teleport found an unresolved map object.");
            return Word(record, 0) == 0;
        }

        ushort Next(ushort bound)
        {
            RandomStep step = EpisodeTwoRandomRules.Next(state, bound);
            state = step.State;
            return step.Value;
        }
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset)
        => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    static int Cell(int x, int y) => 0x0CF2 + (y * 64 + x) * 3;
}
