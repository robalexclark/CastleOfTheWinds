using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

// Original1020:179f–18da: logical selection only; captions/layout are separate.
internal static class InventoryTransferSelectionRules
{
    internal static void Apply(byte[] data, bool reachedUiTail, bool fromHand, bool targetIsIcon, bool targetIsList, ushort sourceCount, ushort targetFixedSlot = 7)
    {
        if (!reachedUiTail) return;
        ushort Read(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2));
        void Put(int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset, 2), value);
        ushort sourceRow = Read(0x4914);
        if (!fromHand && (sourceRow >= 2 || sourceRow >= Read(0x4cbc)))
            throw new ArgumentException("Transfer selection requires its declared source object-list row.");
        if (!targetIsIcon)
        {
            Put(0x4914, targetIsList ? (ushort)1 : ushort.MaxValue);
            if (!targetIsList) Put(0x4156, targetFixedSlot);
            else if (Read(0x4b7e) == ushort.MaxValue) Put(0x4b7e, 0);
        }
        if (!fromHand)
        {
            int row = 0x4b60 + sourceRow * 17;
            ushort selected = Read(row + 13);
            Put(row + 13, Read(row + 15) == 0 || sourceCount == 0 ? ushort.MaxValue :
                (short)selected >= (short)sourceCount ? unchecked((ushort)(selected - 1)) : selected);
        }
    }
}
