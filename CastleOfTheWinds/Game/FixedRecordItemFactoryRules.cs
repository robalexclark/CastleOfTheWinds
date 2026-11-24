namespace CastleOfTheWinds.Game;

public static class FixedRecordItemFactoryRules
{
    // Episode I1070:0e92/12d4 ignore mode/depth and store the low subtype byte.
    public static byte[] Create(ushort kind, ushort subtype)
    {
        if (kind is not (17 or 19)) throw new ArgumentOutOfRangeException(nameof(kind)); // recovery-guard: e1-item-factory-dispatch
        var item = new byte[22]; item[0] = (byte)kind; item[1] = (byte)subtype; item[10] = 0x10;
        if (kind == 17) { item[2] = 10; item[9] = 1; }
        else item[8] = 0x20;
        return item;
    }
}
