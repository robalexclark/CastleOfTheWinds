using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoDungeonCorridorRules
{
    // Native C2 1038:1350; unhandled trap object allocation is delegated to the level builder.
    public static void Carve(Span<byte> data, ReadOnlySpan<byte> tileAppearances, ReadOnlySpan<byte> tileFloorClasses,
        ushort startDirection, ushort endDirection,
        MapPosition start, MapPosition target, Func<MapPosition, byte, byte> createTrap, ref uint random)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected the original C2 data segment.");
        if (startDirection > 7 || endDirection > 7) throw new ArgumentOutOfRangeException(nameof(startDirection));
        ArgumentNullException.ThrowIfNull(createTrap);
        Check(data, start); Check(data, target);
        uint state = random;
        ushort Next(ushort bound)
        {
            RandomStep step = EpisodeTwoRandomRules.Next(state, bound);
            state = step.State;
            return step.Value;
        }

        MapPosition roomFloor = Step(start, (ushort)((startDirection + 4) & 7));
        Set(data, target, Next(2) == 0 ? (byte)1 : Next(2) == 0 ? (byte)16 : (byte)25);
        MapPosition current = Step(target, endDirection);
        MapPosition previous = target;
        bool joined = Tile(data, current) == 1;
        if (!joined)
        {
            Set(data, current, 1);
            joined = TouchesFloor(data, tileAppearances, tileFloorClasses, current, (ushort)((endDirection + 4) & 7));
        }

        int dx = roomFloor.X - current.X, dy = roomFloor.Y - current.Y;
        if (!joined && dx != 0 && dy != 0)
        {
            ushort direction = dx < 0 ? dy < 0 ? (ushort)7 : (ushort)5 : dy < 0 ? (ushort)1 : (ushort)3;
            while (!joined && dx != 0 && dy != 0)
            {
                previous = current;
                current = Step(current, direction);
                joined = Tile(data, current) == 1;
                if (!joined)
                {
                    Set(data, current, 1);
                    joined = TouchesFloor(data, tileAppearances, tileFloorClasses, current, ushort.MaxValue);
                }
                switch (direction)
                {
                    case 1: Corner(data, new((short)(current.X - 1), current.Y), 38); Corner(data, new(current.X, (short)(current.Y + 1)), 41); break;
                    case 3: Corner(data, new((short)(current.X - 1), current.Y), 40); Corner(data, new(current.X, (short)(current.Y - 1)), 39); break;
                    case 5: Corner(data, new((short)(current.X + 1), current.Y), 41); Corner(data, new(current.X, (short)(current.Y - 1)), 38); break;
                    case 7: Corner(data, new((short)(current.X + 1), current.Y), 39); Corner(data, new(current.X, (short)(current.Y + 1)), 40); break;
                }
                dx = roomFloor.X - current.X;
                dy = roomFloor.Y - current.Y;
            }
        }
        if (!joined && (dx != 0 || dy != 0))
        {
            ushort direction = dx == 0 ? dy < 0 ? (ushort)0 : (ushort)4 : dx < 0 ? (ushort)6 : (ushort)2;
            ushort excluded = (ushort)((direction + 4) % 8);
            do
            {
                if (dx == 0 && dy == 0) break;
                previous = current;
                current = Step(current, direction);
                joined = Tile(data, current) == 1;
                if (!joined)
                {
                    Set(data, current, 1);
                    joined = TouchesFloor(data, tileAppearances, tileFloorClasses, current, excluded);
                }
                dx = roomFloor.X - current.X;
                dy = roomFloor.Y - current.Y;
            } while (!joined);
        }
        if (!joined)
        {
            Set(data, current, Next(2) == 0 ? (byte)1 : (byte)16);
            if (Next(3) == 0)
            {
                ushort kind = SelectTrap(data, ref state);
                if (kind == 11 && data[0x0096] == 0x1b) kind = 3;
                byte index = createTrap(previous, (byte)kind);
                int offset = Offset(data, previous);
                data[offset + 2] = index;
                if (index != 0) { data[offset] = 34; data[offset + 1] |= 17; }
            }
        }
        random = state;
    }

    static ushort SelectTrap(ReadOnlySpan<byte> data, ref uint random)
    {
        ushort difficulty = Word(data, 0x3d98 + Word(data, 0x0096) * 36);
        return EpisodeTwoLevelSelectionRules.Select(0, data.Slice(0x412, 24), difficulty, ref random);
    }

    static bool TouchesFloor(ReadOnlySpan<byte> data, ReadOnlySpan<byte> tileAppearances,
        ReadOnlySpan<byte> tileFloorClasses, MapPosition point, ushort excluded)
    {
        if (tileAppearances.Length != 256 || tileFloorClasses.Length != 256)
            throw new ArgumentException("Expected all native C2 tile floor classes and appearances.");
        for (ushort direction = 0; direction < 8; direction += 2)
        {
            if (direction == excluded) continue;
            byte tile = Tile(data, Step(point, direction));
            byte category = (byte)(tileFloorClasses[tile] & 0x7f);
            byte appearance = (byte)(tileAppearances[tile] & 0x3f);
            if (appearance == 48) appearance = data[0x411f + tile];
            if (category == 2 && appearance == 0) return true;
        }
        return false;
    }

    static void Corner(Span<byte> data, MapPosition point, byte tile)
        => Set(data, point, Tile(data, point) == 0 ? tile : (byte)1);
    static byte Tile(ReadOnlySpan<byte> data, MapPosition point) => data[Offset(data, point)];
    static void Set(Span<byte> data, MapPosition point, byte tile) => data[Offset(data, point)] = tile;
    static MapPosition Step(MapPosition point, ushort direction)
        => MovementRules.GetDestination((ushort)(direction + 1), point)!.Value;
    static int Offset(ReadOnlySpan<byte> data, MapPosition point)
    {
        Check(data, point);
        return 0x0cf2 + (point.Y * 64 + point.X) * 3;
    }
    static void Check(ReadOnlySpan<byte> data, MapPosition point)
    {
        ushort width = Word(data, 0x0388), height = Word(data, 0x038a);
        if (width is < 1 or > 64 || height is < 1 or > 64 || (uint)point.X >= width || (uint)point.Y >= height)
            throw new ArgumentOutOfRangeException(nameof(point));
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
