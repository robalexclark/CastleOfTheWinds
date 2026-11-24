using System.Buffers.Binary;

namespace CastleOfTheWinds.Recovery;

public static class SpecialRoomRecovery
{
    // Native10b8:0000 copies25 bytes; fixed-room definitions18..22 share the table with random definitions0..17.
    public static byte[] ReadDefinition(NeImage image, int index)
    {
        if ((uint)index >= 23) throw new ArgumentOutOfRangeException(nameof(index)); // recovery-guard: e1-level-cache-transition
        return Code(image).AsSpan(0x6e + index * 25, 25).ToArray();
    }
    // Native1050:224c follows this level table; keep its descriptor bytes raw until the full path is replayed.
    public static byte[] ReadFixedRoomTable(NeImage image, int level)
    {
        if (level is < 3 or > 20) throw new ArgumentOutOfRangeException(nameof(level)); // recovery-guard: e1-level-cache-transition
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0") throw new NotSupportedException("Fixed-room tables require the supplied episode-one image."); // recovery-guard: e1-level-cache-transition
        byte[] code = image.Data(image.Segments[10]); int pointer = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0x67 + level * 36));
        if (pointer == 0) return [];
        if (pointer + 2 > code.Length) throw new InvalidDataException("Invalid fixed-room table pointer."); // recovery-guard: e1-level-cache-transition
        int count = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(pointer)); int length = 2 + count * 27;
        if (pointer + length > code.Length) throw new InvalidDataException("Invalid fixed-room descriptor table."); // recovery-guard: e1-level-cache-transition
        return code.AsSpan(pointer, length).ToArray();
    }
    // Native10b8:071a joins the12-byte header and the separate original tile grid.
    public static byte[] ReadShape(NeImage image, int index)
    {
        if ((uint)index >= 14) throw new ArgumentOutOfRangeException(nameof(index)); // recovery-guard: e1-level-cache-transition
        byte[] code = Code(image); int header = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0x43 + index * 2));
        int grid = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0x634 + index * 2));
        int length = code[header] * code[header + 1]; var shape = new byte[12 + length];
        code.AsSpan(header, 12).CopyTo(shape); code.AsSpan(grid, length).CopyTo(shape.AsSpan(12)); return shape;
    }
    static byte[] Code(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0") throw new NotSupportedException("Special-room tables require the supplied episode-one image."); // recovery-guard: e1-level-cache-transition
        return image.Data(image.Segments[23]);
    }
}
