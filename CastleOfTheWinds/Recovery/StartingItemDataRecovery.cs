using System.Buffers.Binary;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public sealed record StartingItems(byte[] Bag, byte[] QuantityContainer, byte[] Weapon, byte[][] Quantities);

public static class StartingItemDataRecovery
{
    public static StartingItems Read(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Starting item definitions are established only for the supplied episode-one executable.");
        var code = image.Data(image.Segments[14]);
        byte[] Container(byte subtype)
        {
            int entry = 0xc7e + subtype * 38;
            var record = new byte[subtype == 13 ? 65 : 45]; record[0] = 16; record[1] = subtype;
            code.AsSpan(entry + 4, 4).CopyTo(record.AsSpan(2)); code.AsSpan(entry + 8, 24).CopyTo(record.AsSpan(12));
            record[9] = (byte)(0x81 | ((code[entry] & 1) << 4) | ((code[entry + 2] & 1) << 5));
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(38), 1);
            if (subtype == 13)
            {
                record[9] |= 0x40; BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(36), 4); BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(38), 4);
                for (int i = 0; i < 4; i++) record[40 + i * 5] = 18;
            }
            return record;
        }
        var weapon = new byte[22]; weapon[0] = 6; weapon[1] = 2; weapon[8] = 0x80; weapon[10] = 0x10;
        const int weaponEntry = 0x24da + 20;
        code.AsSpan(weaponEntry + 2, 4).CopyTo(weapon.AsSpan(2));
        ItemEffectRecordRules.Append(ref weapon, 0, BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(weaponEntry + 6)),
            BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(weaponEntry + 8)), BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(weaponEntry)), 13, 3);
        var quantities = new byte[4][];
        for (int i = 0; i < 4; i++) { quantities[i] = new byte[22]; quantities[i][0] = 18; quantities[i][1] = (byte)(i + 1); quantities[i][9] = 9; quantities[i][10] = 0x10; }
        return new(Container(1), Container(13), weapon, quantities);
    }
}
