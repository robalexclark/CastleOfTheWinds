using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class StoryEventRules
{
    // Episode I 1088:177c..17a9 and1aee: history mark, ordinary story event clear and tile event disable.
    public static ushort Begin(Span<byte> obj, Span<byte> cell, Span<byte> history)
    {
        if (obj.Length != 8 || cell.Length != 3 || cell[2] == 0 || obj[5] >> 2 != 9) throw new ArgumentException("Expected a resolved ordinary story event.");
        ushort id = BinaryPrimitives.ReadUInt16LittleEndian(obj[6..]);
        if (id is < 1 or > 15 || history.Length < 16) throw new ArgumentException("Unsupported original history page.");
        history[id] = 1; obj[5] &= 3; BinaryPrimitives.WriteUInt16LittleEndian(obj[6..], 0); cell[1] &= 0xfe;
        return id;
    }
}
