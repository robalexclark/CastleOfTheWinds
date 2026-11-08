using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

internal static class CombatBonusRules
{
    internal static void ApplyCustom(Span<byte> data, ushort mask, ushort hit, ushort damage, bool remove = false)
    {
        if (!remove) { Append(data, mask, hit, damage); return; }
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data[0x4d26..]);
        if (!Contains(data, count, mask)) throw new InvalidOperationException("The combat bonus to remove is not active.");
        Remove(data, mask);
    }

    internal static void Apply(Span<byte> data, ushort type, bool remove)
    {
        ReadOnlySpan<(ushort Mask, ushort Hit, ushort Damage)> rows = type switch
        {
            25 => [(0x0100, 0x0202, 0), (2, 0x0303, 0), (0x0020, 0x0404, 0)],
            26 => [(4, 0x0303, 0)],
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
        if (remove)
        {
            int count = BinaryPrimitives.ReadUInt16LittleEndian(data[0x4d26..]);
            foreach (var row in rows)
                if (!Contains(data, count, row.Mask)) throw new InvalidOperationException("The combat bonus to remove is not active.");
            foreach (var row in rows) Remove(data, row.Mask);
        }
        else foreach (var row in rows) Append(data, row.Mask, row.Hit, row.Damage);
    }

    static bool Contains(ReadOnlySpan<byte> data, int count, ushort mask)
    {
        for (int i = 0; i < count; i++)
            if (BinaryPrimitives.ReadUInt16LittleEndian(data[(0x4d70 + i * 6)..]) == mask) return true;
        return false;
    }

    static void Append(Span<byte> data, ushort mask, ushort hit, ushort damage)
    {
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data[0x4d26..]);
        int offset = unchecked((ushort)(0x4d70 + count * 6));
        Put(data, offset, mask); Put(data, offset + 2, hit); Put(data, offset + 4, damage);
        Put(data, 0x4d26, unchecked((ushort)(count + 1)));
    }

    static void Remove(Span<byte> data, ushort mask)
    {
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data[0x4d26..]), index = 0;
        while (BinaryPrimitives.ReadUInt16LittleEndian(data[(0x4d70 + index * 6)..]) != mask) index++;
        data.Slice(0x4d70 + (index + 1) * 6, (3 - index) * 6).CopyTo(data[(0x4d70 + index * 6)..]);
        Put(data, 0x4d26, unchecked((ushort)(count - 1)));
    }

    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
