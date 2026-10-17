namespace CastleOfTheWinds.Game;

public readonly record struct InventorySlot(byte Kind, byte Subtype, bool Occupied);

public static class InventorySlotRules
{
    // Episode I 1068:0614. Raw slot/type IDs retain their original meaning without guessed item names.
    public static InventoryEntry Check(int index, InventorySlot slot, byte kind, byte subtype,
        bool playerInventory, byte? slot2ItemSubtype, bool slot5Occupied, ushort silent)
    {
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
        bool conflict = playerInventory && ((index == 5 && kind == 8 && slot2ItemSubtype == 17)
            || (index == 2 && kind == 6 && subtype == 17 && slot5Occupied));
        if (conflict) return new(false, silent == 0 ? (ushort)0x2dc : (ushort)0);
        bool allowed = !slot.Occupied && ((slot.Kind & 0x7f) == 0 || (slot.Kind & 0x7f) == kind)
            && (slot.Subtype == 0 || slot.Subtype == subtype);
        return new(allowed, 0);
    }
}
