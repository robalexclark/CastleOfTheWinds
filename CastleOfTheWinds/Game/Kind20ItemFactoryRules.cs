namespace CastleOfTheWinds.Game;

public static class Kind20ItemFactoryRules
{
    // Episode I 1070:1da2; fixed-room parchment record and effect145.
    public static byte[] Create(ushort subtype)
    {
        var item = new byte[22]; item[0] = 20; item[1] = (byte)subtype; item[8] = 0x10; item[9] = 1; item[10] = 0x10;
        ItemEffectRecordRules.Append(ref item, 0, 1, 0, subtype == 1 ? (ushort)2 : (ushort)5, 0x91, 4);
        return item;
    }
}
