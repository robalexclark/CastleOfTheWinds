using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class QuantityItemRules
{
    // Episode I 1070:20d8, applied to a newly allocated zeroed record.
    public static byte[] Create(int denomination, uint quantity)
    {
        if (denomination is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(denomination));
        var item = new byte[22];
        item[0] = 18;
        item[1] = (byte)denomination;
        item[9] = 9;
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(18), quantity);
        return item;
    }
}
