using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct HighScoreUpdate(bool Inserted, byte[]? File, bool WriteFailed);

// Episode I1008:260c/26ec/27ba. The writer deliberately leaves the live table encoded.
public static class HighScoreRules
{
    public const int TableOffset = 0x41e0, RecordSize = 0xb0, TableSize = RecordSize * 10;

    public static void Load(byte[] data, byte[]? file, bool readOpenSuccess = true)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected the complete native data segment.", nameof(data));
        var table = data.AsSpan(TableOffset, TableSize);
        // Native2682 compares only AX, ignoring the high word returned by ftell.
        if (readOpenSuccess && file is not null && (file.Length & 0xffff) == TableSize)
            for (int n = 0; n < TableSize; n++) table[n] = (byte)(file[n] ^ 0x55);
        else table.Clear();
    }

    public static (byte[]? File, bool WriteFailed) Write(byte[] data, byte[]? file, bool writeOpenSuccess = true)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected the complete native data segment.", nameof(data));
        if (!writeOpenSuccess) return (file,true);
        var table=data.AsSpan(TableOffset,TableSize);
        for (int n = 0; n < TableSize; n++) table[n] ^= 0x55;
        return (table.ToArray(),false);
    }

    public static HighScoreUpdate Update(byte[] data, byte[]? file, Func<uint> wealth, bool writeOpenSuccess = true, bool readOpenSuccess = true)
    {
        Load(data,file,readOpenSuccess);

        ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
        uint Dword(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset));
        int Row(int index) => TableOffset + index * RecordSize;
        int Category(int row) => (data[row + 0x5c] & 14) >> 1;
        bool Winner(int row) => (data[row + 0x5c] & 1) != 0;
        int category = Word(0x4c60), last = Row(9), index = 9;
        if ((data[0x4eb7] & 1) != 0)
        {
            if (Winner(last) && Category(last) >= category && Dword(0x3cfa) > Dword(last + 0x58))
                return new(false, file, false);
            while (index != 0 && !Winner(Row(index - 1))) index--;
            while (index != 0 && Category(Row(index - 1)) < category) index--;
            while (index != 0 && Dword(Row(index - 1) + 0x58) > Dword(0x3cfa) && Category(Row(index - 1)) == category) index--;
        }
        else
        {
            if (unchecked((int)Dword(last + 0x50)) > unchecked((int)Dword(0x4d06)) && Category(last) >= category)
                return new(false, file, false);
            while (index != 0 && !Winner(Row(index - 1)) && Category(Row(index - 1)) < category) index--;
            while (index != 0 && !Winner(Row(index - 1)) && Category(Row(index - 1)) == category &&
                unchecked((int)Dword(Row(index - 1) + 0x50)) <= unchecked((int)Dword(0x4d06))) index--;
        }
        int row = Row(index);
        if (index < 9) data.AsSpan(row, (9-index)*RecordSize).CopyTo(data.AsSpan(row+RecordSize));
        if (data[0x40ae] == 0) data.AsSpan(0x1ba,9).CopyTo(data.AsSpan(row));
        else CopyString(data,0x40ae,row);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(row+0x50),Dword(0x4d06));
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(row+0x54),wealth()/100);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(row+0x58),Dword(0x3cfa));
        data[row+0x5c] = (byte)((data[row+0x5c] & 0xf0) | (data[0x4eb7] & 1) | ((Word(0x4c60)<<1) & 14));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(row+0x5e),(ushort)(Word(row+0x5e)&0xe000));
        CopyString(data,0x4d8e,row+0x60);
        var written=Write(data,file,writeOpenSuccess);
        return new(true,written.File,written.WriteFailed);
    }

    static void CopyString(byte[] data, int source, int destination)
    {
        // Native SCASB counts before forward MOVSW/MOVSB; both pointers are even.
        int length = 0;
        while (length < 65535 && data[(source+length++)&65535] != 0) { }
        for (int n = 0; n < length; n++) data[(destination+n)&65535] = data[(source+n)&65535];
    }
}
