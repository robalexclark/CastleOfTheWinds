using System.Buffers.Binary;
using System.Text;

namespace CastleOfTheWinds.Recovery;

public static class OriginalTextRecovery
{
    // Episode I 1060:0000 and Episode II 1060:0000: CS-relative string pointers, not Windows string-table resources.
    public static string Read(NeImage image, ushort id)
    {
        int segment, tableLow, tableHigh;
        if (image.Sha256 == "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            (segment, tableLow, tableHigh) = (12, 0x4594, 0x4504);
        else if (image.Sha256 == "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e")
            (segment, tableLow, tableHigh) = (9, 0x47F5, 0x4765);
        else
            throw new InvalidDataException("This text lookup is recovered only for the supplied Castle of the Winds executables.");
        var strings = image.Data(image.Segments[segment]);
        int entry = (id < 300 ? tableLow : tableHigh) + id * 2;
        if (entry + 2 > strings.Length) throw new InvalidDataException("Text pointer exceeds its original segment.");
        int start = BinaryPrimitives.ReadUInt16LittleEndian(strings.AsSpan(entry));
        if (start >= strings.Length) throw new InvalidDataException("Text exceeds its original segment.");
        int length = strings.AsSpan(start).IndexOf((byte)0);
        if (length < 0) throw new InvalidDataException("Unterminated original text.");
        // Byte-preserving view, consistent with the resource workbench; supported equipment names are ASCII.
        return Encoding.Latin1.GetString(strings, start, length);
    }
}
