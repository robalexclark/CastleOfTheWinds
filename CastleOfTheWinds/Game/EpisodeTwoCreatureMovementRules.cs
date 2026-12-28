namespace CastleOfTheWinds.Game;

using System.Buffers.Binary;

public static class EpisodeTwoCreatureMovementRules
{
    public static bool TryRunSpecies120NoDueTurn(byte[] data, byte[] actor,
        byte[] creatureDefinitions, byte[] terrainDefinitions, out bool active, bool stairArrival)
    {
        active = false;
        if (data.Length != 65536 || actor.Length < 38 || creatureDefinitions.Length < 0xbd + 121 * 0x12 ||
            terrainDefinitions.Length < 0xf6 + 256 * 4)
            throw new ArgumentException("Expected C2 world state, creature definitions and terrain definitions.");
        if (actor[1] != 120 || actor[22] >= 64 || actor[23] >= 64 || data[0x4e22] >= 64 || data[0x4e23] >= 64)
            return false;

        if (actor[2] < actor[4]) actor[2]++;
        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        int distance = MovementRules.GetDistance(origin, player);
        bool visible = VisibilityRules.HasLineOfSight(origin, player, point =>
        {
            byte tile = data[0x0cf2 + (point.Y * 64 + point.X) * 3];
            return (terrainDefinitions[0xf6 + tile * 4] & 0x40) == 0;
        });
        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(10));
        if ((flags & 1) == 0 && distance < creatureDefinitions[0xbd + 120 * 0x12 + 4] && visible)
        {
            RandomStep wake = EpisodeTwoRandomRules.Next(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)), 2);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), wake.State);
            if (wake.Value != 0) actor[10] |= 1;
        }
        uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
        // An actor sharing the arrival stair synchronizes without pursuing the player.
        if (stairArrival && distance == 0 && flags == 0x050f && data[0x0cf2 + (origin.Y * 64 + origin.X) * 3] is 18 or 19)
        {
            actor[11] &= 0xfe;
            BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
            return true;
        }
        active = (actor[10] & 1) != 0;
        if (active)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) < now) return false;
            ushort level = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x96));
            bool synchronize = data[0x4fce] == 0
                ? (stairArrival ? level is 19 or 23 or 25 or 26 or 27 : level is 15 or 18 or 20 or 21 or 26 or 27)
                : stairArrival && level == 24 && data[0x4fce] == 1;
            if (!synchronize) return true;
        }
        BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
        return true;
    }

    public static bool TryRunSpecies24NoDueTurn(byte[] data, byte[] actor,
        byte[] creatureDefinitions, byte[] terrainDefinitions, out bool active)
    {
        active = false;
        if (data.Length != 65536 || actor.Length < 38 || creatureDefinitions.Length < 0xbd + 25 * 0x12 ||
            terrainDefinitions.Length < 0xf6 + 256 * 4)
            throw new ArgumentException("Expected C2 world state, species definitions and terrain definitions.");
        if (actor[1] != 24 || actor[22] >= 64 || actor[23] >= 64 || data[0x4e22] >= 64 || data[0x4e23] >= 64)
            return false;

        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        int distance = MovementRules.GetDistance(origin, player);
        byte range = creatureDefinitions[0xbd + 24 * 0x12 + 4];
        bool visible = VisibilityRules.HasLineOfSight(origin, player, point =>
        {
            byte tile = data[0x0cf2 + (point.Y * 64 + point.X) * 3];
            return (terrainDefinitions[0xf6 + tile * 4] & 0x40) == 0;
        });
        bool seesPlayer = visible && (distance < range ||
            (data[0x0cf2 + (player.Y * 64 + player.X) * 3 + 1] & 4) != 0);
        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(10));
        if ((flags & 0x201) == 0 && distance < range && seesPlayer)
        {
            if ((flags & 0x80) == 0)
            {
                RandomStep wake = EpisodeTwoRandomRules.Next(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)), 2);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), wake.State);
                if (wake.Value != 0) actor[10] |= 1;
            }
            else actor[10] |= 1;
        }
        if ((actor[10] & 1) == 0)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14),
                BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a)));
            return true;
        }

        // The due turn clears the melee defence modifier when the giant acts.
        if (seesPlayer) { actor[24] = data[0x4e22]; actor[25] = data[0x4e23]; }
        uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
        if (BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) < now) return false;
        return true;
    }

    public static bool TryRunSpecies119NoDueTurn(byte[] data, byte[] actor,
        byte[] creatureDefinitions, byte[] terrainDefinitions, out bool active)
    {
        active = false;
        if (data.Length != 65536 || actor.Length < 38 || creatureDefinitions.Length < 0xbd + 120 * 0x12 ||
            terrainDefinitions.Length < 0xf6 + 256 * 4)
            throw new ArgumentException("Expected C2 world state, species definitions and terrain definitions.");
        if (actor[1] != 119 || actor[22] >= 64 || actor[23] >= 64 || data[0x4e22] >= 64 || data[0x4e23] >= 64)
            return false;

        uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
        uint due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(10));
        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        bool visible = VisibilityRules.HasLineOfSight(origin, player, point =>
        {
            byte tile = data[0x0cf2 + (point.Y * 64 + point.X) * 3];
            return (terrainDefinitions[0xf6 + tile * 4] & 0x40) == 0;
        });
        if ((flags & 1) == 0 && (flags & 0x201) == 0 &&
            MovementRules.GetDistance(origin, player) < creatureDefinitions[0xbd + 119 * 0x12 + 4] && visible)
        {
            RandomStep wake = EpisodeTwoRandomRules.Next(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)), 2);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), wake.State);
            if (wake.Value != 0) actor[10] |= 1;
        }
        if ((actor[10] & 1) != 0 && due < now) return false;
        BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
        return true;
    }

    public static bool TryRunSpecies97NoDueTurn(byte[] data, byte[] actor,
        byte[] creatureDefinitions, byte[] terrainDefinitions)
    {
        if (data.Length != 65536 || actor.Length < 38 ||
            creatureDefinitions.Length < 0xbd + 98 * 0x12 || terrainDefinitions.Length < 0xf6 + 256 * 4)
            throw new ArgumentException("Expected C2 world state, species definitions and terrain definitions.");
        if (actor[1] != 97) return false;
        int x = actor[23], y = actor[22], playerX = data[0x4e23], playerY = data[0x4e22];
        if (x >= 64 || y >= 64 || playerX >= 64 || playerY >= 64) return false;
        uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
        if (BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) < now) return false;
        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(10));
        byte range = creatureDefinitions[0xbd + actor[1] * 0x12 + 4];
        if ((flags & 0x201) == 0 && MovementRules.GetDistance(new((short)x, (short)y), new((short)playerX, (short)playerY)) < range &&
            VisibilityRules.HasLineOfSight(new((short)x, (short)y), new((short)playerX, (short)playerY), point =>
            {
                byte tile = data[0x0cf2 + (point.Y * 64 + point.X) * 3];
                return (terrainDefinitions[0xf6 + tile * 4] & 0x40) == 0;
            }))
        {
            RandomStep roll = EpisodeTwoRandomRules.Next(
                BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)), 2);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), roll.State);
            if (roll.Value != 0) actor[10] |= 1;
        }
        BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
        return true;
    }

    public static bool TryRunCommonClockOnlyTurn(byte[] data, byte[] actor,
        byte[] creatureDefinitions, byte[] terrainDefinitions, ref uint random)
    {
        if (data.Length != 65536 || actor.Length < 38 || creatureDefinitions.Length < 0xc9 + 59 * 0x12 ||
            terrainDefinitions.Length < 0xf6 + 256 * 4)
            throw new ArgumentException("Expected C2 world state, creature definitions and terrain definitions.");
        if (actor[1] is < 35 or > 58) return false;
        int x = actor[23], y = actor[22], playerX = data[0x4e23], playerY = data[0x4e22];
        if (x >= 64 || y >= 64 || playerX >= 64 || playerY >= 64) return false;
        byte range = creatureDefinitions[0xbd + actor[1] * 0x12 + 4];
        bool canWake = (BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(10)) & 0x201) == 0 &&
            MovementRules.GetDistance(new((short)x, (short)y), new((short)playerX, (short)playerY)) < range &&
            VisibilityRules.HasLineOfSight(new((short)x, (short)y), new((short)playerX, (short)playerY), point =>
            {
                byte tile = data[0x0cf2 + (point.Y * 64 + point.X) * 3];
                return (terrainDefinitions[0xf6 + tile * 4] & 0x40) == 0;
            });
        if (canWake)
        {
            RandomStep wake = EpisodeTwoRandomRules.Next(random, 2);
            random = wake.State;
            if (wake.Value != 0) actor[10] |= 1;
        }
        uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
        uint clock = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
        if (clock < now && (actor[10] & 1) != 0) return false;
        BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
        return true;
    }

    internal static bool TryRunCustomClockOnlyTurn(byte[] data, byte[] actor,
        byte[] creatureDefinitions, byte[] terrainDefinitions, ref uint random)
    {
        if (data.Length != 65536 || actor.Length < 38 || creatureDefinitions.Length < 0xbd + 67 * 0x12 ||
            terrainDefinitions.Length < 0xf6 + 256 * 4)
            throw new ArgumentException("Expected C2 world state, creature definitions and terrain definitions.");
        ushort wakeMask = actor[1] switch { 1 => 0x201, 66 => 1, _ => 0 };
        if (wakeMask == 0) return false;
        int x = actor[23], y = actor[22], playerX = data[0x4e23], playerY = data[0x4e22];
        if (x >= 64 || y >= 64 || playerX >= 64 || playerY >= 64) return false;
        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(10));
        byte range = creatureDefinitions[0xbd + actor[1] * 0x12 + 4];
        if ((flags & wakeMask) == 0 && MovementRules.GetDistance(new((short)x, (short)y), new((short)playerX, (short)playerY)) < range &&
            VisibilityRules.HasLineOfSight(new((short)x, (short)y), new((short)playerX, (short)playerY), point =>
            {
                byte tile = data[0x0cf2 + (point.Y * 64 + point.X) * 3];
                return (terrainDefinitions[0xf6 + tile * 4] & 0x40) == 0;
            }))
        {
            RandomStep wake = EpisodeTwoRandomRules.Next(random, 2);
            random = wake.State;
            if (wake.Value != 0) actor[10] |= 1;
        }
        uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
        if (BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) < now && (actor[10] & 1) != 0) return false;
        BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
        return true;
    }

    internal static bool IsSpecies136ClockOnlyTurn(byte[] data, byte[] actor, byte[] terrainDefinitions)
    {
        if (data.Length != 65536 || actor.Length < 38 || terrainDefinitions.Length < 0xf6 + 256 * 4)
            throw new ArgumentException("Expected C2 world state, actor and terrain definitions.");
        if (actor[1] != 136 || actor[22] >= 64 || actor[23] >= 64 ||
            data[0x4e22] >= 64 || data[0x4e23] >= 64) return false;
        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        int distance = MovementRules.GetDistance(origin, player);
        ushort messageState = BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(30));
        if (distance > 2 || distance == 2 && messageState != 0 || distance == 1 && messageState == 1)
            return true;
        if (distance != 2) return false;
        return !VisibilityRules.HasLineOfSight(origin, player, point =>
        {
            byte tile = data[0x0cf2 + (point.Y * 64 + point.X) * 3];
            return (terrainDefinitions[0xf6 + tile * 4] & 0x40) == 0;
        });
    }

    internal static bool IsSpecies136VisibleMessageTurn(byte[] data, byte[] actor, byte[] terrainDefinitions) =>
        actor.Length >= 38 && actor[1] == 136 && actor[22] < 64 && actor[23] < 64 &&
        data.Length == 65536 && data[0x4e22] < 64 && data[0x4e23] < 64 &&
        MovementRules.GetDistance(new((short)actor[23], (short)actor[22]),
            new((short)data[0x4e23], (short)data[0x4e22])) == 2 &&
        BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(30)) == 0 &&
        !IsSpecies136ClockOnlyTurn(data, actor, terrainDefinitions);

    public static void RelocateToEmptyCell(Span<byte> data, Span<byte> creature, Span<byte> mapObject,
        ReadOnlySpan<byte> creatureCode, byte objectIndex, MapPosition destination)
    {
        if (data.Length < 0x4a68 || creature.Length < 30 || mapObject.Length != 8 || creatureCode.Length < 0xaa7 + 49)
            throw new ArgumentException("Expected a C2 actor, map object, data segment and creature code tables.");
        ushort actorHandle = BinaryPrimitives.ReadUInt16LittleEndian(creature.Slice(28));
        if (objectIndex == 0 || creature[6] == 0 || actorHandle == 0 ||
            BinaryPrimitives.ReadUInt16LittleEndian(mapObject) != actorHandle ||
            mapObject[4..].IndexOfAnyExcept((byte)0) >= 0)
            throw new NotSupportedException("C2 relocation requires a matching actor source map object.");

        int originX = creature[23], originY = creature[22];
        int width = BinaryPrimitives.ReadUInt16LittleEndian(data[0x38a..]);
        int height = BinaryPrimitives.ReadUInt16LittleEndian(data[0x388..]);
        int x = destination.X, y = destination.Y;
        if (originX >= width || originY >= height || originX >= 64 || originY >= 64 ||
            x < 0 || x >= width || y < 0 || y >= height || x >= 64 || y >= 64)
            throw new NotSupportedException("C2 creature relocation destination is outside the recovered map.");
        int oldCell = 0x0cf2 + (originY * 64 + originX) * 3;
        int newCell = 0x0cf2 + (y * 64 + x) * 3;
        if (data[oldCell + 2] != objectIndex || data[newCell + 2] != 0 || data[newCell] == 0x10)
            throw new NotSupportedException("C2 creature relocation requires its matching source object and an empty non-door destination.");

        int headingX = Math.Clamp(x - originX + 3, 0, 6), headingY = Math.Clamp(y - originY + 3, 0, 6);
        uint delay = (uint)Math.Max(1, creature[7] * 50 / creature[6]);
        data[oldCell + 2] = 0;
        data[newCell + 2] = objectIndex;
        creature[21] = creatureCode[0xaa7 + headingY * 7 + headingX];
        creature[22] = (byte)y;
        creature[23] = (byte)x;
        BinaryPrimitives.WriteUInt32LittleEndian(creature.Slice(14),
            unchecked(BinaryPrimitives.ReadUInt32LittleEndian(creature.Slice(14)) + delay));
    }

    public static bool CanEnter(ReadOnlySpan<byte> creatureDefinitions, ReadOnlySpan<byte> terrainDefinitions,
        ushort width, ushort height, MapPosition player, int x, int y, byte terrain, byte originTerrain,
        ushort mode, byte species, ushort? objectFirstWord)
    {
        if (creatureDefinitions.Length < 0xc9 + 256 * 0x12 || terrainDefinitions.Length < 0xf6 + 256 * 4 ||
            width == 0 || height == 0 || x is < 0 or > ushort.MaxValue || y is < 0 or > ushort.MaxValue ||
            player.X < 0 || player.Y < 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (x == width || x == ushort.MaxValue || y == height || y == ushort.MaxValue ||
            player.X == x && player.Y == y || objectFirstWord is > 0)
            return false;

        ushort traits = (ushort)(creatureDefinitions[0xc9 + species * 0x12] |
            creatureDefinitions[0xca + species * 0x12] << 8);
        if (terrain == 0x19 && (traits & 0x40) != 0 || terrain == 0x10 && (traits & 6) != 0)
            return true;
        if ((terrain is 0 or 9 || terrain is >= 0x26 and <= 0x29 || terrain is >= 0x41 and <= 0x44 ||
             terrain is >= 0x5d and <= 0x60) && (traits & 0x20) != 0 &&
            (originTerrain == 0 || mode is 0 or 1))
            return true;
        return (terrainDefinitions[0xf6 + terrain * 4] & 0x80) != 0;
    }

    public static MapPosition? ChoosePursuitStep(MapPosition origin, MapPosition target, Func<MapPosition, bool> canEnter,
        bool verticalFirst = false)
    {
        ArgumentNullException.ThrowIfNull(canEnter);
        if (origin.X is < 0 or > 255 || origin.Y is < 0 or > 255 || target.X is < 0 or > 255 || target.Y is < 0 or > 255)
            throw new ArgumentOutOfRangeException(nameof(origin));

        int dx = target.X - origin.X, dy = target.Y - origin.Y;
        int sx = Math.Sign(dx), sy = Math.Sign(dy);
        bool Try(int x, int y, out MapPosition destination)
        {
            destination = new((short)x, (short)y);
            return canEnter(destination);
        }

        if (dx != 0 && dy != 0 && Try(origin.X + sx, origin.Y + sy, out var diagonal)) return diagonal;
        if (dy != 0 && Try(origin.X, origin.Y + sy, out var vertical)) return vertical;
        if (dx != 0 && Try(origin.X + sx, origin.Y, out var horizontal)) return horizontal;
        MapPosition? Vertical()
        {
            if (dy == 0) return null;
            int side = dx < 0 ? -1 : 1;
            if (Try(origin.X + side, origin.Y + sy, out var first)) return first;
            return Try(origin.X - side, origin.Y + sy, out var second) ? second : null;
        }
        MapPosition? Horizontal()
        {
            if (dx == 0) return null;
            int side = dy < 0 ? -1 : 1;
            if (Try(origin.X + sx, origin.Y + side, out var first)) return first;
            return Try(origin.X + sx, origin.Y - side, out var second) ? second : null;
        }
        return verticalFirst ? Vertical() ?? Horizontal() : Horizontal() ?? Vertical();
    }
}
