using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct DungeonWindowSizeResult(bool UpdateScrollBars,
    ushort VerticalMaximum, ushort HorizontalMaximum, ushort VerticalPosition, ushort HorizontalPosition,
    bool CompleteTerminalPhase);

public readonly record struct StatusWindowSizeResult(ushort Maximum, ushort Position);

public static class DungeonWindowSizeRules
{
    // Episode I DungeonWndProc1000:0c08..0d2c, followed by its0fa1 common tail.
    // Width/height are the LOWORD/HIWORD client pixels from WM_SIZE, not map dimensions.
    // The caller owns SetScrollRange/SetScrollPos and phase4's1008:35b8 continuation.
    // Moving/resizing the native window may also paint; this rule performs no paint.
    public static DungeonWindowSizeResult Apply(Span<byte> data, ushort clientWidth, ushort clientHeight)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        ushort height = (ushort)(clientHeight >> 5), width = (ushort)(clientWidth >> 5);
        Put(data, 0x4d68, height); Put(data, 0x495e, width);
        ushort left = (ushort)Math.Max(0, data[0x4d1d] - width / 2);
        ushort top = (ushort)Math.Max(0, data[0x4d1c] - height / 2);
        bool targetPhase = data[0x4eb6] == 3;
        Put(data, targetPhase ? 0x495a : 0x3d84, left);
        Put(data, targetPhase ? 0x4ce2 : 0x4be8, top);
        Put(data, 0x3cf6, unchecked((ushort)(top + height)));
        Put(data, 0x4dde, unchecked((ushort)(left + width)));
        Put(data, 0x334, (ushort)(height < 5 ? 0 : 3));
        Put(data, 0x338, (ushort)(height < 5 ? 1 : height >> 1));
        Put(data, 0x336, (ushort)(width < 5 ? 0 : 3));
        Put(data, 0x33a, (ushort)(width < 5 ? 1 : width >> 1));
        return new(data[0x4eb6] == 1,
            unchecked((ushort)(Word(data, 0x480) - height)),
            unchecked((ushort)(Word(data, 0x482) - width)),
            Word(data, 0x4be8), Word(data, 0x3d84), data[0x4eb6] == 4);
    }

    // Episode I StatusWndProc1000:1048..1095. The caller applies the vertical
    // SetScrollRange(0,Maximum,false) and SetScrollPos(Position,true) operations.
    public static StatusWindowSizeResult ApplyStatus(Span<byte> data, ushort clientHeight)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        ushort lines = (ushort)(clientHeight / Word(data, 0x4134));
        Put(data, 0x4912, lines);
        ushort maximum = (ushort)Math.Max(0, 5 - lines);
        ushort position = Math.Min(Word(data, 0x4152), maximum);
        Put(data, 0x4152, position);
        return new(maximum, position);
    }

    // DescriptionWndProc1000:1800..1840 is deliberately not a scalar-only rule:
    // after48c0=height/fontHeight and4cba=unchecked(30-48c0), it calls1048:020a.
    // A successful native GetDC there recomputes4bec[30] with DrawText0450 for
    // each nonnull3d2a message record. That text-measurement host is not recovered.

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
