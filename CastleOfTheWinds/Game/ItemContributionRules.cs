using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct ItemContribution(uint Weight, uint Word10);

public static class ItemContributionRules
{
    // Episode I 1078:0000; table bytes come from the original segment, not invented item constants.
    public static ItemContribution Read(ReadOnlySpan<byte> record, ReadOnlySpan<byte> tables)
    {
        if (record.Length < 10) throw new ArgumentException("Expected the raw item header.", nameof(record));
        byte flags = record[9], kind = record[0], subtype = record[1];
        if ((flags & 0x80) != 0)
        {
            if (record.Length < 36) throw new ArgumentException("Expected the complete container contribution fields.", nameof(record));
            return new(BinaryPrimitives.ReadUInt32LittleEndian(record[((flags & 0x10) != 0 ? 28 : 12)..]),
                BinaryPrimitives.ReadUInt32LittleEndian(record[((flags & 0x20) != 0 ? 32 : 16)..]));
        }
        if (kind == 18 && record.Length < 22) throw new ArgumentException("Expected the quantity field.", nameof(record));
        int offset = kind switch { 6 => 0x454 + subtype * 13 + 4, 7 => 0x6f6 + subtype * 12 + 4,
            8 => 0x5e8 + subtype * 14 + 6, 9 => 0x56a + subtype * 14 + 6, _ => -1 };
        if (offset >= 0)
        {
            if (offset > tables.Length - 8) throw new ArgumentException("Item contribution lookup exceeds original table bytes.", nameof(tables));
            return new(BinaryPrimitives.ReadUInt32LittleEndian(tables[offset..]), BinaryPrimitives.ReadUInt32LittleEndian(tables[(offset + 4)..]));
        }
        return kind switch
        {
            2 => new(150, 200), 3 or 5 => new(200, 350), 4 => new(750, 5000),
            10 or 11 => new(500, 2000), 12 => new(500, 6000), 13 => new(30, 50), 14 => new(1500, 4000),
            17 => new(500, 500), 18 => new(BinaryPrimitives.ReadUInt32LittleEndian(record[18..]), BinaryPrimitives.ReadUInt32LittleEndian(record[18..])),
            19 => new(5000, 5000), 20 => new(100, 100), _ => new(200, 200)
        };
    }
}
