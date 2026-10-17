using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public sealed record EmptyPlayerInventory(byte[] Record, ushort Load, bool RefreshStatus);

public static class PlayerInventoryRules
{
    // Episode I 1068:1a62, successful zero-initialized allocation; items are created afterward.
    public static EmptyPlayerInventory CreateEmpty(byte strength, ReadOnlySpan<byte> slotKinds)
    {
        if (strength > 100) throw new ArgumentOutOfRangeException(nameof(strength));
        if (slotKinds.Length != 15) throw new ArgumentException("Expected the original 15 slot-kind bytes.", nameof(slotKinds));
        var record = new byte[115]; record[9] = 0xc0;
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(36), 15); BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(38), 15);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(24), 1000000);
        for (int i = 0; i < 15; i++) record[40 + i * 5] = (byte)(slotKinds[i] & 0x7f);
        record[0x69] |= 0x80; record[0x70] = 13;
        var capacity = InventoryCapacityRules.Change(strength, true, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(20), capacity.Capacity);
        var load = InventoryCapacityRules.RecalculateLoad(0, capacity.Capacity, true, 0);
        return new(record, load.Value, load.RefreshStatus);
    }
}
