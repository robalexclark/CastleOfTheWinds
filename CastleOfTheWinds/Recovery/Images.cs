using System.Buffers.Binary;

namespace CastleOfTheWinds.Recovery;

public static class Images
{
    public static int GroupIconIndex(NeImage image, ushort group)
    {
            byte[] directory = image.Data(image.Resources[FindResource(image, "group-icon", group)]);
            if (directory.Length < 6 || BinaryPrimitives.ReadUInt16LittleEndian(directory) != 0 || BinaryPrimitives.ReadUInt16LittleEndian(directory.AsSpan(2)) != 1)
                throw new InvalidDataException("Invalid original icon group.");
            int count = BinaryPrimitives.ReadUInt16LittleEndian(directory.AsSpan(4));
            if (count > (directory.Length - 6) / 14) throw new InvalidDataException("Truncated icon group.");
            for (int entry = 0; entry < count; entry++)
            {
                int p = 6 + entry * 14;
                if (directory[p] == 32 && directory[p + 1] == 32 && BinaryPrimitives.ReadUInt16LittleEndian(directory.AsSpan(p + 6)) == 4)
                    return FindResource(image, "icon", BinaryPrimitives.ReadUInt16LittleEndian(directory.AsSpan(p + 12)));
            }
            throw new InvalidDataException("No original 32px 16-color icon variant.");
            }

    static int FindResource(NeImage image, string type, int id)
    {
        int index = image.Resources.FindIndex(resource => resource.Type == type && resource.Name == id.ToString());
        if (index < 0) throw new InvalidDataException($"Missing original {type} resource {id}.");
        return index;
    }

    // shortcut: only the observed Windows 3.x RGB and RLE4 DIBs, extend when another format is found.
    public static byte[] Bitmap(byte[] dib)
    {
        var (width, height, bits, palette) = Header(dib);
        long stride = ((long)width * bits + 31) / 32 * 4;
        long pixels = 40L + palette * 4;
        uint compression = BinaryPrimitives.ReadUInt32LittleEndian(dib.AsSpan(16));
        long imageSize = compression == 0 ? stride * height : BinaryPrimitives.ReadUInt32LittleEndian(dib.AsSpan(20));
        if (imageSize <= 0 || pixels + imageSize > dib.Length) throw new InvalidDataException("Truncated bitmap pixels.");
        byte[] bmp = new byte[checked(dib.Length + 14)];
        bmp[0] = (byte)'B'; bmp[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(2), bmp.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(10), checked((int)pixels + 14));
        dib.CopyTo(bmp, 14);
        return bmp;
    }
    public static byte[] Icon(byte[] dib)
    {
        var (width, height, bits, palette) = Header(dib);
        if (BinaryPrimitives.ReadUInt32LittleEndian(dib.AsSpan(16)) != 0) throw new InvalidDataException("Compressed icons are unsupported.");
        if (width > 256 || height % 2 != 0 || height / 2 > 256) throw new InvalidDataException("Invalid icon dimensions.");
        long stride = ((long)width * bits + 31) / 32 * 4;
        long maskStride = ((long)width + 31) / 32 * 4;
        if (40L + palette * 4 + (stride + maskStride) * (height / 2) > dib.Length) throw new InvalidDataException("Truncated icon pixels or mask.");
        byte[] ico = new byte[checked(dib.Length + 22)];
        BinaryPrimitives.WriteUInt16LittleEndian(ico.AsSpan(2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(ico.AsSpan(4), 1);
        ico[6] = (byte)(width == 256 ? 0 : width);
        ico[7] = (byte)(height / 2 == 256 ? 0 : height / 2);
        ico[8] = (byte)(palette >= 256 ? 0 : palette);
        BinaryPrimitives.WriteUInt16LittleEndian(ico.AsSpan(10), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(ico.AsSpan(12), bits);
        BinaryPrimitives.WriteInt32LittleEndian(ico.AsSpan(14), dib.Length);
        BinaryPrimitives.WriteInt32LittleEndian(ico.AsSpan(18), 22);
        dib.CopyTo(ico, 22);
        return ico;
    }
    static (int Width, int Height, ushort Bits, int Palette) Header(byte[] dib)
    {
        if (dib.Length < 40 || BinaryPrimitives.ReadUInt32LittleEndian(dib) != 40) throw new InvalidDataException("Expected BITMAPINFOHEADER.");
        int width = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(4));
        int height = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(8));
        ushort planes = BinaryPrimitives.ReadUInt16LittleEndian(dib.AsSpan(12));
        ushort bits = BinaryPrimitives.ReadUInt16LittleEndian(dib.AsSpan(14));
        uint compression = BinaryPrimitives.ReadUInt32LittleEndian(dib.AsSpan(16));
        uint colors = BinaryPrimitives.ReadUInt32LittleEndian(dib.AsSpan(32));
        if (width <= 0 || height <= 0 || planes != 1 || !(compression == 0 || compression == 2 && bits == 4) || bits is not (1 or 4 or 8 or 24 or 32)) throw new InvalidDataException("Unsupported DIB format.");
        uint maximumColors = bits <= 8 ? 1u << bits : 256;
        if (colors > maximumColors) throw new InvalidDataException("Invalid palette size.");
        int palette = checked((int)(colors != 0 ? colors : bits <= 8 ? 1u << bits : 0));
        return (width, height, bits, palette);
    }
}
