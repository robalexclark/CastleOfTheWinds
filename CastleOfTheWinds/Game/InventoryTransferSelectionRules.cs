using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

// Original1020:179f–18da: logical selection only; captions/layout are separate.
internal static class InventoryTransferSelectionRules
{
    internal static void Apply(byte[] data, bool reachedUiTail, bool fromHand, bool targetIsIcon, bool targetIsList, ushort sourceCount, ushort targetFixedSlot = 7)
    {
        if (!reachedUiTail) return;
        ushort Read(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2));
        ushort sourceRow = Read(0x4914);
        if (!fromHand && (sourceRow >= 2 || sourceRow >= Read(0x4cbc)))
            throw new ArgumentException("Transfer selection requires its declared source object-list row.");
        ApplyPhysicalRows(data, fromHand ? null : sourceRow, !targetIsIcon && targetIsList ? (ushort)1 : null,
            targetIsIcon, sourceCount, targetFixedSlot);
    }

    // Same179f–18da reducer for actual live child-row identities, not only the
    // two-row declared development adapter used by Apply above.
    internal static void ApplyPhysicalRows(byte[] data, ushort? sourceRow, ushort? targetRow,
        bool targetIsIcon, ushort sourceCount, ushort targetFixedSlot = 7)
    {
        ushort Read(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2));
        void Put(int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset, 2), value);
        if (sourceRow is ushort source && source >= Read(0x4cbc) || targetRow is ushort target && target >= Read(0x4cbc))
            throw new ArgumentException("Transfer selection requires its live physical object-list rows.");
        if (!targetIsIcon)
        {
            Put(0x4914, targetRow ?? ushort.MaxValue);
            if (targetRow is not ushort destination) Put(0x4156, targetFixedSlot);
            else if (Read(0x4b60 + destination * 17 + 13) == ushort.MaxValue) Put(0x4b60 + destination * 17 + 13, 0);
        }
        if (sourceRow is ushort index)
        {
            int row = 0x4b60 + index * 17;
            ushort selected = Read(row + 13);
            Put(row + 13, Read(row + 15) == 0 || sourceCount == 0 ? ushort.MaxValue :
                (short)selected >= (short)sourceCount ? unchecked((ushort)(selected - 1)) : selected);
        }
    }
}
