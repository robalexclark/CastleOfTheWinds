using System.Buffers.Binary;
using System.Text;

namespace CastleOfTheWinds.Recovery;

public static class OriginalTextRecovery
{
    // Episode I 1060:0000: CS-relative string pointers, not Windows string-table resources.
    public static string Read(NeImage image, ushort id)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("This text lookup is recovered only for the supplied episode-one executable.");
        var strings = image.Data(image.Segments[12]);
        int entry = (id < 300 ? 0x4594 : 0x4504) + id * 2;
        if (entry + 2 > strings.Length) throw new InvalidDataException("Text pointer exceeds its original segment.");
        int start = BinaryPrimitives.ReadUInt16LittleEndian(strings.AsSpan(entry));
        if (start >= strings.Length) throw new InvalidDataException("Text exceeds its original segment.");
        int length = strings.AsSpan(start).IndexOf((byte)0);
        if (length < 0) throw new InvalidDataException("Unterminated original text.");
        // Byte-preserving view, consistent with the resource workbench; supported equipment names are ASCII.
        return Encoding.Latin1.GetString(strings, start, length);
    }
}
