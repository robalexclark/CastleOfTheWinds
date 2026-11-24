using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class SpecialRoomRules
{
    // Native1050:206c; shape byte0 is height, byte1 width, followed by a12-byte header and row-major tiles.
    public static void Apply(Span<byte> data, ReadOnlySpan<byte> graphics, MapPosition origin,
        ReadOnlySpan<byte> shape, ReadOnlySpan<byte> definition, bool lit,
        Func<(byte Index, byte[] Record)> allocate, ref uint random)
    {
        if (data.Length != 65536 || graphics.Length < 0x50c || shape.Length < 12 || definition.Length != 25)
            throw new ArgumentException("Expected original special-room data, definitions and shape."); // recovery-guard: e1-level-cache-transition
        ArgumentNullException.ThrowIfNull(allocate); // recovery-guard: e1-level-cache-transition
        int height = shape[0], width = shape[1];
        if (height < 1 || width < 1 || shape.Length != 12 + height * width) throw new ArgumentException("Invalid special-room grid."); // recovery-guard: e1-level-cache-transition
        Check(data, origin); Check(data, new((short)(origin.X + width - 1), (short)(origin.Y + height - 1)));
        for (int entry = 1; entry < 25; entry += 6)
            if (definition[entry] != 255) Check(data, EventPosition(origin, definition, entry));
        int metadata = 0x3d88 + Word(data, 0x96) * 36;
        if (metadata + 2 > data.Length) throw new ArgumentException("Invalid level metadata."); // recovery-guard: e1-level-cache-transition
        uint state = random;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            byte tile = shape[12 + y * width + x]; int cell = 0xce2 + ((origin.Y + y) * 64 + origin.X + x) * 3;
            byte marker = graphics[0x10d + tile * 4];
            if (lit && ((marker & 127) == 2 || (marker & 128) != 0)) data[cell + 1] |= 12;
            if (tile != 0) data[cell + 1] |= 32;
            data[cell] = tile;
        }
        for (int entry = 1; entry < 25; entry += 6)
        {
            if (definition[entry] == 255) continue;
            var point = EventPosition(origin, definition, entry); int cell = 0xce2 + (point.Y * 64 + point.X) * 3;
            byte tile = definition[entry + 2], kind = definition[entry + 3]; ushort value = Word(definition, entry + 4);
            data[cell] = tile;
            if (value == 0 && kind == 0) continue;
            var allocated = allocate();
            if (allocated.Index == 0 || allocated.Record.Length != 8) throw new NotSupportedException("Special-room event allocation failed."); // recovery-guard: e1-level-cache-transition
            data[cell + 2] = allocated.Index; byte[] record = allocated.Record;
            if (kind == 0 && value == 255)
            {
                byte category = graphics[0x10f + tile * 4]; int cap = category == 5 ? 23 : category == 9 ? 27 : 0;
                if (cap != 0)
                {
                    ushort bound = unchecked((ushort)(Math.Min((int)Word(data, metadata), cap) - 1));
                    var step = OriginalRandomRules.Next(state, bound); state = step.State; value = unchecked((ushort)(step.Value + 1));
                }
            }
            else if (kind != 0)
            {
                ushort flags = (ushort)((Word(record, 4) & 0x3ff) ^ (unchecked((byte)(kind << 2)) << 8));
                Put(record, 4, flags);
                if (kind == 8) { Put(record, 6, value); value = 0; }
            }
            record[4] = (byte)((record[4] & 128) | (value & 127));
            data[cell + 1] |= 1; if (tile == 34) data[cell + 1] |= 16;
        }
        random = state;
    }
    static MapPosition EventPosition(MapPosition origin, ReadOnlySpan<byte> definition, int entry)
        => new((short)(origin.X + unchecked((sbyte)definition[entry + 1])), (short)(origin.Y + unchecked((sbyte)definition[entry])));
    static void Check(ReadOnlySpan<byte> data, MapPosition point)
    {
        ushort width = Word(data, 0x482), height = Word(data, 0x480);
        if (width is < 1 or > 64 || height is < 1 or > 64 || (uint)point.X >= width || (uint)point.Y >= height) throw new ArgumentOutOfRangeException(nameof(point)); // recovery-guard: e1-level-cache-transition
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
