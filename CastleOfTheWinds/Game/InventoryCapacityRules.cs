namespace CastleOfTheWinds.Game;

public readonly record struct InventoryCapacityChange(uint Capacity, bool RecalculateInventory);

public readonly record struct InventoryLoadChange(ushort Value, bool RefreshStatus);

public static class InventoryCapacityRules
{
    // Episode I 1068:1ce4; DS:4d18 retains a raw name until its consumers are recovered.
    public static InventoryLoadChange RecalculateLoad(uint weight, uint capacity, bool inventoryPresent, ushort currentValue)
    {
        if (!inventoryPresent) return new(currentValue, false);
        if (capacity == 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (weight < (capacity >> 1)) return new(50, true);
        uint numerator = unchecked((weight * 2 - (capacity & 0xfffffffeu)) * 50);
        return new(unchecked((ushort)(numerator / capacity + 50)), true);
    }

    // Episode I 1080:175e. Caller applies RecalculateLoad when RecalculateInventory is true.
    public static InventoryCapacityChange Change(byte strength, bool inventoryPresent, uint currentCapacity)
    {
        if (!inventoryPresent) return new(currentCapacity, false);
        ushort value = unchecked((ushort)(sbyte)strength);
        uint capacity = 25000;
        if (value < 32) capacity = unchecked((uint)(25000 - (32 - value) * 500));
        else if (value > 48) capacity = (uint)unchecked((ushort)(value * 1000 + 0x4480)) + 25000;
        return new(capacity, true);
    }
}
