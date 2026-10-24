using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoItemPropertyRules
{
    // Episode II 1050:0b7a; callers own the native item's logical handle.
    public static bool Append(ref byte[] record, ushort parameter1, ushort parameter2, ushort parameter3,
        ushort parameter4, ushort parameter5, byte flags)
    {
        if (record.Length < 12) throw new ArgumentException("C2 item-property record header is truncated.", nameof(record));
        ushort countAndCapacity = BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(10));
        int count = countAndCapacity & 0x0f, capacity = (countAndCapacity >> 4) & 0x0f;
        if (count > capacity) throw new InvalidDataException("C2 item-property count exceeds its capacity.");
        if (count == capacity)
        {
            Array.Resize(ref record, count * 10 + 0x20);
            countAndCapacity = (ushort)((countAndCapacity & 0xff0f) | (((count + 2) & 0x0f) << 4));
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10), countAndCapacity);
        }
        int slot = 12 + count * 10;
        if (slot + 10 > record.Length) throw new InvalidDataException("C2 item-property record is shorter than its capacity.");
        ushort first = BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(slot));
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(slot), (ushort)((first & 0xfc00) | (parameter5 & 0x03ff)));
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(slot + 4), parameter4);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(slot + 6), parameter2);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(slot + 8), parameter3);
        ushort encodedParameter = (ushort)(parameter1 << 2);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(slot + 2),
            (ushort)(encodedParameter ^ (record[slot + 2] & 3)));
        if ((flags & 0x01) != 0) { record[slot + 1] |= 0x04; record[8] |= 0x01; }
        if ((flags & 0x02) != 0) { record[slot + 1] |= 0x08; record[8] |= 0x02; }
        if ((flags & 0x04) != 0)
        {
            record[slot + 1] |= 0x10; record[8] |= 0x04;
            if ((flags & 0x10) != 0) record[slot + 1] |= 0x40;
        }
        if ((flags & 0x20) != 0) { record[slot + 1] |= 0x20; record[8] |= 0x08; }
        if ((flags & 0x08) != 0) record[slot + 1] |= 0x80;
        countAndCapacity = BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(10));
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10),
            (ushort)((countAndCapacity & 0xfff0) | ((count + 1) & 0x0f)));
        return true;
    }
}
