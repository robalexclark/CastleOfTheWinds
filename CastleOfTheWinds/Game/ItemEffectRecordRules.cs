using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ItemEffectRecordRules
{
    // Native allocation header;10b0:22e6 compacts saved records to populated count,
    // retaining a22-byte minimum even when the effect-capacity nibble is zero.
    public static bool HasLayout(ReadOnlySpan<byte> item, int count) =>
        item.Length >= 22 && (item[10] & 15) == count && (item[10] >> 4) >= count &&
        item.Length == Math.Max(22, 12 + (item[10] >> 4) * 10);

    // Episode I 1068:0b7c. Returns whether logical storage grew; does not execute the stored effect.
    public static bool Append(ref byte[] item, ushort duration, ushort arg0, ushort arg1, ushort parameter, ushort kind, byte flags,
        Action<byte[], int>? beforeGrow = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Length < 12) throw new ArgumentException("Expected an item effect header.", nameof(item));
        int count = item[10] & 15, capacity = item[10] >> 4;
        if (count > capacity || item.Length < 12 + capacity * 10) throw new ArgumentException("Invalid effect count/capacity/storage.", nameof(item));
        bool grown = count == capacity;
        if (grown)
        {
            if (count > 13) throw new ArgumentOutOfRangeException(nameof(item), "Native effect-capacity nibble would overflow.");
            beforeGrow?.Invoke(item, 12 + (count + 2) * 10);
            Array.Resize(ref item, 12 + (count + 2) * 10);
            item[10] = (byte)((item[10] & 15) | ((count + 2) << 4));
        }
        int offset = 12 + count * 10;
        ushort word = (ushort)((BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(offset)) & 0xfc00) | (kind & 0x3ff));
        if ((flags & 1) != 0) { word |= 0x400; item[8] |= 1; }
        if ((flags & 2) != 0) { word |= 0x800; item[8] |= 2; }
        if ((flags & 4) != 0) { word |= 0x1000; item[8] |= 4; if ((flags & 16) != 0) word |= 0x4000; }
        if ((flags & 32) != 0) { word |= 0x2000; item[8] |= 8; }
        if ((flags & 8) != 0) word |= 0x8000;
        BinaryPrimitives.WriteUInt16LittleEndian(item.AsSpan(offset), word);
        BinaryPrimitives.WriteUInt16LittleEndian(item.AsSpan(offset + 2), unchecked((ushort)((duration << 2) | (item[offset + 2] & 3))));
        BinaryPrimitives.WriteUInt16LittleEndian(item.AsSpan(offset + 4), parameter);
        BinaryPrimitives.WriteUInt16LittleEndian(item.AsSpan(offset + 6), arg0);
        BinaryPrimitives.WriteUInt16LittleEndian(item.AsSpan(offset + 8), arg1);
        item[10] = (byte)((item[10] & 0xf0) | (count + 1));
        return grown;
    }
}
