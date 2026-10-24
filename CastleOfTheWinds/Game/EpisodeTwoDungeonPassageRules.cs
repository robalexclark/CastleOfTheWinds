using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct EpisodeTwoDungeonPassage(
    ushort StartDirection, ushort EndDirection, MapPosition Start, MapPosition Target);

public static class EpisodeTwoDungeonPassageRules
{
    public static EpisodeTwoDungeonPassage Select(byte[] data, ReadOnlySpan<byte> roomRecord,
        ushort roomWidth, ushort roomHeight, ushort originX, ushort originY, ref uint random)
    {
        ushort mapWidth = Word(data, 0x0388), mapHeight = Word(data, 0x038A);
        uint state = random;
        int right = originX + roomWidth, bottom = originY + roomHeight;
        int step = Next(1) == 1 ? 1 : -1;
        int y = (roomHeight >> 1) + originY;
        uint x = 0;
        if (Next(1) == 1)
        {
            y += (roomHeight >> 1) * step;
            x = (uint)((roomWidth >> 1) + originX);
        }

        bool found = false;
        for (int row = 0; row < mapWidth && !found; row++)
        {
            uint column = x;
            for (int col = 0; col < mapHeight; col++)
            {
                if (data[0x0CF2 + (y * 64 + (int)column) * 3] == 1 &&
                    (y < originY || y > bottom || column < originX || column > right))
                {
                    found = true;
                    x = column;
                    break;
                }
                column = (column + 1) % mapHeight;
            }
            if (found) break;
            y += step;
            if (y == mapWidth) y = 0;
            else if (y < 0) y = mapWidth - 1;
        }
        if (!found) throw new NotSupportedException("C2 passage selector found no exterior room floor.");

        int startX = (int)x, startY = y, targetX, targetY;
        ushort firstDirection, secondDirection;
        if (startY < originY - 1 && startX <= right)
        {
            secondDirection = 0;
            if (roomRecord.IsEmpty)
            {
                targetY = originY - 1;
                targetX = Next((ushort)(roomWidth - 1)) + originX + 1;
            }
            else
            {
                if (startX < originX && (roomRecord[2] & 8) != 0) secondDirection = 6;
                targetY = AddSigned(roomRecord, secondDirection / 2 * 2 + 4, originY);
                targetX = AddSigned(roomRecord, secondDirection / 2 * 2 + 5, originX);
            }
            if (startY < originY - 2)
                firstDirection = 0;
            else
                firstDirection = (ushort)(startX < targetX ? 6 : 2);
        }
        else if (startX < right || bottom < startY)
        {
            if (bottom <= startY && originX - 1 <= startX)
            {
                secondDirection = 4;
                if (roomRecord.IsEmpty)
                {
                    targetY = bottom;
                    targetX = Next((ushort)(roomWidth - 1)) + originX + 1;
                }
                else
                {
                    if (right < startX && (roomRecord[2] & 2) != 0) secondDirection = 2;
                    targetY = AddSigned(roomRecord, secondDirection / 2 * 2 + 4, originY);
                    targetX = AddSigned(roomRecord, secondDirection / 2 * 2 + 5, originX);
                }
                firstDirection = targetY + 2 < startY ? (ushort)4 : (ushort)(startX < targetX ? 6 : 2);
            }
            else
            {
                secondDirection = 6;
                if (roomRecord.IsEmpty)
                {
                    targetY = Next((ushort)(roomHeight - 1)) + originY + 1;
                    targetX = originX - 1;
                }
                else
                {
                    if (bottom < startY && (roomRecord[2] & 4) != 0) secondDirection = 4;
                    targetY = AddSigned(roomRecord, secondDirection / 2 * 2 + 4, originY);
                    targetX = AddSigned(roomRecord, secondDirection / 2 * 2 + 5, originX);
                }
                firstDirection = startX < targetX - 2 ? (ushort)6 : (ushort)(startY < targetY ? 0 : 4);
            }
        }
        else
        {
            secondDirection = 2;
            if (roomRecord.IsEmpty)
            {
                targetY = Next((ushort)(roomHeight - 1)) + originY;
                targetX = right;
            }
            else
            {
                if (startY < originY && (roomRecord[2] & 1) != 0) secondDirection = 0;
                targetY = AddSigned(roomRecord, secondDirection / 2 * 2 + 4, originY);
                targetX = AddSigned(roomRecord, secondDirection / 2 * 2 + 5, originX);
            }
            firstDirection = targetX + 2 < startX ? (ushort)2 : (ushort)(startY < targetY ? 0 : 4);
        }

        random = state;
        return new(firstDirection, secondDirection, new((short)startX, (short)startY),
            new((short)targetX, (short)targetY));

        ushort Next(ushort bound)
        {
            RandomStep draw = EpisodeTwoRandomRules.Next(state, bound);
            state = draw.State;
            return draw.Value;
        }

        ushort AddSigned(ReadOnlySpan<byte> memory, int offset, ushort origin)
            => unchecked((ushort)(origin + (sbyte)memory[offset]));
    }

    public static EpisodeTwoDungeonPassage Carve(byte[] data, ReadOnlySpan<byte> tileAppearances,
        ReadOnlySpan<byte> tileFloorClasses, ReadOnlySpan<byte> roomRecord, ushort roomWidth,
        ushort roomHeight, ushort originX, ushort originY,
        Func<MapPosition, byte, byte> createTrap, ref uint random)
    {
        EpisodeTwoDungeonPassage passage = Select(data, roomRecord, roomWidth, roomHeight, originX, originY, ref random);
        EpisodeTwoDungeonCorridorRules.Carve(data, tileAppearances, tileFloorClasses,
            passage.StartDirection, passage.EndDirection, passage.Start, passage.Target, createTrap, ref random);
        return passage;
    }

    static ushort Word(byte[] data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2));
}
