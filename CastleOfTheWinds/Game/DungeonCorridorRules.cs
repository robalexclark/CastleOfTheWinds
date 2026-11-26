using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class DungeonCorridorRules
{
    // Native1050:0f16; direction4 first selects an axis and the side with more free map space.
    public static void FromRoom(Span<byte> data, ReadOnlySpan<byte> graphics, MapPosition origin,
        short roomWidth, short roomHeight, ushort direction, ReadOnlySpan<byte> specialRoom,
        Func<MapPosition, byte, byte> createTrap, ref uint random)
    {
        if (data.Length != 65536 || roomWidth < 2 || roomHeight < 2 || direction is not (0 or 2 or 4 or 6) || !specialRoom.IsEmpty && specialRoom.Length < 12)
            throw new ArgumentException("Expected a bounded dungeon room and cardinal exit direction.");
        Check(data, origin); Check(data, new((short)(origin.X + roomWidth), (short)(origin.Y + roomHeight)));
        uint state = random;
        ushort Next(ushort bound) { var step = OriginalRandomRules.Next(state, bound); state = step.State; return step.Value; }
        if (direction == 4)
            direction = Next(2) == 0 ? Word(data, 0x482) - roomWidth - origin.X < origin.X ? (ushort)6 : (ushort)2
                : Word(data, 0x480) - roomHeight - origin.Y < origin.Y ? (ushort)0 : (ushort)4;
        bool special = !specialRoom.IsEmpty;
        if (!special)
        {
            bool available = false;
            int length = direction is 0 or 4 ? roomWidth : roomHeight;
            for (int offset = 1; offset < length; offset++)
            {
                var candidate = direction switch
                {
                    0 => new MapPosition((short)(origin.X + offset), (short)(origin.Y - 1)),
                    2 => new MapPosition((short)(origin.X + roomWidth), (short)(origin.Y + offset)),
                    4 => new MapPosition((short)(origin.X + offset), (short)(origin.Y + roomHeight)),
                    _ => new MapPosition((short)(origin.X - 1), (short)(origin.Y + offset))
                };
                if (Tile(data, candidate) == 0) { available = true; break; }
            }
            // Native retry has no termination when every ordinary exit cell is occupied.
            if (!available) throw new NotSupportedException("This room has no unused exit on the selected side.");
        }
        MapPosition start, target;
        do
        {
            if (special)
            {
                start = Port(origin, specialRoom, direction);
            }
            else start = direction switch
            {
                0 => new((short)(origin.X + Next((ushort)(roomWidth - 1)) + 1), (short)(origin.Y - 1)),
                2 => new((short)(origin.X + roomWidth), (short)(origin.Y + Next((ushort)(roomHeight - 1)) + 1)),
                4 => new((short)(origin.X + Next((ushort)(roomWidth - 1)) + 1), (short)(origin.Y + roomHeight)),
                _ => new((short)(origin.X - 1), (short)(origin.Y + Next((ushort)(roomHeight - 1)) + 1))
            };
            int distance = Next(10) + 6;
            // The original north/west clamp is unsigned: zero becomes1; negative wrapped endpoints are unsupported.
            ushort backward = unchecked((ushort)((direction == 0 ? start.Y : start.X) - distance));
            if (backward == 0) backward = 1;
            target = direction switch
            {
                0 => new(start.X, unchecked((short)backward)),
                2 => new((short)Math.Min(Word(data, 0x482) - 2, start.X + distance), start.Y),
                4 => new(start.X, (short)Math.Min(Word(data, 0x480) - 2, start.Y + distance)),
                _ => new(unchecked((short)backward), start.Y)
            };
        } while (!special && Tile(data, start) != 0);
        Carve(data, graphics, start, target, direction, direction, createTrap, ref state); random = state;
    }

    // Native1050:0eb2/16ea scans existing floor outside the new room, then carves its connection.
    public static void ConnectRoom(Span<byte> data, ReadOnlySpan<byte> graphics, MapPosition origin,
        short roomWidth, short roomHeight, ReadOnlySpan<byte> specialRoom,
        Func<MapPosition, byte, byte> createTrap, ref uint random)
    {
        if (data.Length != 65536 || roomWidth < 2 || roomHeight < 2 || !specialRoom.IsEmpty && specialRoom.Length < 12)
            throw new ArgumentException("Expected a bounded dungeon room.");
        Check(data, origin); Check(data, new((short)(origin.X + roomWidth), (short)(origin.Y + roomHeight)));
        uint state = random;
        ushort Next(ushort bound) { var step = OriginalRandomRules.Next(state, bound); state = step.State; return step.Value; }
        // Both source draws use bound1: they advance RNG but always select upward scanning from column0.
        _ = Next(1); _ = Next(1);
        int right = origin.X + roomWidth, bottom = origin.Y + roomHeight, row = origin.Y + roomHeight / 2;
        MapPosition? found = null;
        for (int scanned = 0; scanned < Word(data, 0x480) && found is null; scanned++)
        {
            for (short x = 0; x < Word(data, 0x482); x++)
                if (Tile(data, new(x, (short)row)) == 1 && (row < origin.Y || row > bottom || x < origin.X || x > right))
                { found = new(x, (short)row); break; }
            row--; if (row < 0) row = Word(data, 0x480) - 1;
        }
        if (found is not MapPosition target) throw new NotSupportedException("Native1050:16ea no-floor connection requires its uninitialized caller-stack coordinate."); // recovery-guard: e1-level-cache-transition
        bool special = !specialRoom.IsEmpty; ushort startDirection, endDirection; MapPosition start;
        if (target.Y < origin.Y - 1 && target.X <= right)
        {
            startDirection = special && target.X < origin.X && (specialRoom[2] & 8) != 0 ? (ushort)6 : (ushort)0;
            start = special ? Port(origin, specialRoom, startDirection) : new((short)(origin.X + Next((ushort)(roomWidth - 1)) + 1), (short)(origin.Y - 1));
            endDirection = target.Y < origin.Y - 2 ? (ushort)0 : target.X < start.X ? (ushort)6 : (ushort)2;
        }
        else if (target.X < right || target.Y > bottom)
        {
            if (target.Y >= bottom && target.X >= origin.X - 1)
            {
                startDirection = special && target.X > right && (specialRoom[2] & 2) != 0 ? (ushort)2 : (ushort)4;
                start = special ? Port(origin, specialRoom, startDirection) : new((short)(origin.X + Next((ushort)(roomWidth - 1)) + 1), (short)bottom);
                endDirection = start.Y + 2 < target.Y ? (ushort)4 : target.X < start.X ? (ushort)6 : (ushort)2;
            }
            else
            {
                startDirection = special && target.Y > bottom && (specialRoom[2] & 4) != 0 ? (ushort)4 : (ushort)6;
                start = special ? Port(origin, specialRoom, startDirection) : new((short)(origin.X - 1), (short)(origin.Y + Next((ushort)(roomHeight - 1)) + 1));
                endDirection = target.X < start.X - 2 ? (ushort)6 : target.Y < start.Y ? (ushort)0 : (ushort)4;
            }
        }
        else
        {
            startDirection = special && target.Y < origin.Y && (specialRoom[2] & 1) != 0 ? (ushort)0 : (ushort)2;
            start = special ? Port(origin, specialRoom, startDirection) : new((short)right, (short)(origin.Y + Next((ushort)(roomHeight - 1))));
            endDirection = start.X + 2 < target.X ? (ushort)2 : target.Y < start.Y ? (ushort)0 : (ushort)4;
        }
        Carve(data, graphics, start, target, startDirection, endDirection, createTrap, ref state); random = state;
    }
    static MapPosition Port(MapPosition origin, ReadOnlySpan<byte> room, ushort direction)
        => new((short)(origin.X + unchecked((sbyte)room[5 + direction])), (short)(origin.Y + unchecked((sbyte)room[4 + direction])));

    // Native1050:1136; the callback allocates a map-object slot with the selected trap kind.
    public static void Carve(Span<byte> data, ReadOnlySpan<byte> graphics, MapPosition origin, MapPosition target,
        ushort startDirection, ushort endDirection, Func<MapPosition, byte, byte> createTrap, ref uint random)
    {
        if (data.Length != 65536 || graphics.Length < 0x50c) throw new ArgumentException("Expected original data and terrain definitions.");
        if (startDirection > 7 || endDirection > 7) throw new ArgumentOutOfRangeException(nameof(startDirection));
        ArgumentNullException.ThrowIfNull(createTrap);
        Check(data, origin); Check(data, target);
        ushort level = Word(data, 0x96); int metadata = 0x3d88 + level * 36;
        if (metadata + 2 > data.Length) throw new ArgumentException("Invalid level metadata.");
        uint state = random;
        ushort Next(ushort bound) { var step = OriginalRandomRules.Next(state, bound); state = step.State; return step.Value; }
        target = Step(target, (ushort)((endDirection + 4) & 7)); Check(data, target);
        Set(data, origin, Next(2) == 0 ? (byte)1 : Next(2) == 0 ? (byte)16 : (byte)25);
        var previous = origin; var current = Step(origin, startDirection);
        bool joined = Tile(data, current) == 1;
        if (!joined) { Set(data, current, 1); joined = TouchesFloor(data, graphics, current, (ushort)((startDirection + 4) & 7)); }
        int dx = target.X - current.X, dy = target.Y - current.Y;
        if (dx != 0 && dy != 0)
        {
            ushort direction = dx < 0 ? dy < 0 ? (ushort)7 : (ushort)5 : dy < 0 ? (ushort)1 : (ushort)3;
            while (!joined && dx != 0 && dy != 0)
            {
                previous = current; current = Step(current, direction);
                joined = Tile(data, current) == 1;
                if (!joined) { Set(data, current, 1); joined = TouchesFloor(data, graphics, current, ushort.MaxValue); }
                switch (direction)
                {
                    case 1: Corner(data, new((short)(current.X - 1), current.Y), 38); Corner(data, new(current.X, (short)(current.Y + 1)), 41); break;
                    case 3: Corner(data, new((short)(current.X - 1), current.Y), 40); Corner(data, new(current.X, (short)(current.Y - 1)), 39); break;
                    case 5: Corner(data, new((short)(current.X + 1), current.Y), 41); Corner(data, new(current.X, (short)(current.Y - 1)), 38); break;
                    case 7: Corner(data, new((short)(current.X + 1), current.Y), 39); Corner(data, new(current.X, (short)(current.Y + 1)), 40); break;
                }
                dx = target.X - current.X; dy = target.Y - current.Y;
            }
        }
        if (!joined && (dx != 0 || dy != 0))
        {
            ushort direction = dx == 0 ? dy < 0 ? (ushort)0 : (ushort)4 : dx < 0 ? (ushort)6 : (ushort)2;
            ushort excluded = (ushort)((direction + 4) % 8);
            do
            {
                if (dx == 0 && dy == 0) break;
                previous = current; current = Step(current, direction);
                joined = Tile(data, current) == 1;
                if (!joined) { Set(data, current, 1); joined = TouchesFloor(data, graphics, current, excluded); }
                dx = target.X - current.X; dy = target.Y - current.Y;
            } while (!joined);
        }
        if (!joined)
        {
            Set(data, current, Next(2) == 0 ? (byte)1 : (byte)16);
            if (Next(3) == 0)
            {
                ushort kind = LevelSelectionRules.Select(0, Word(data, metadata), data.Slice(0x50a, 24), ref state);
                if (kind == 11 && level is 6 or 20) kind = 3;
                byte index = createTrap(previous, (byte)kind); int offset = Offset(data, previous); data[offset + 2] = index;
                if (index != 0) { data[offset] = 34; data[offset + 1] |= 17; }
            }
        }
        random = state;
    }
    static MapPosition Step(MapPosition point, ushort direction) => MovementRules.GetDestination((ushort)(direction + 1), point)!.Value;
    static bool TouchesFloor(ReadOnlySpan<byte> data, ReadOnlySpan<byte> graphics, MapPosition point, ushort excluded)
    {
        for (ushort direction = 0; direction < 8; direction += 2)
        {
            if (direction == excluded) continue;
            byte tile = Tile(data, Step(point, direction)); byte appearance = (byte)(graphics[0x10e + tile * 4] & 63);
            if (appearance == 48) appearance = data[0x4037 + tile];
            if ((graphics[0x10d + tile * 4] & 127) == 2 && appearance == 0) return true;
        }
        return false;
    }
    static void Corner(Span<byte> data, MapPosition point, byte tile) => Set(data, point, Tile(data, point) == 0 ? tile : (byte)1);
    static byte Tile(ReadOnlySpan<byte> data, MapPosition point) => data[Offset(data, point)];
    static void Set(Span<byte> data, MapPosition point, byte tile) => data[Offset(data, point)] = tile;
    static int Offset(ReadOnlySpan<byte> data, MapPosition point) { Check(data, point); return 0xce2 + (point.Y * 64 + point.X) * 3; }
    static void Check(ReadOnlySpan<byte> data, MapPosition point)
    {
        ushort width = Word(data, 0x482), height = Word(data, 0x480);
        if (width is < 1 or > 64 || height is < 1 or > 64 || (uint)point.X >= width || (uint)point.Y >= height) throw new ArgumentOutOfRangeException(nameof(point));
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
