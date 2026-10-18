using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ItemEnchantmentRules
{
    // Episode I 1070:258e; this sets strength/value/identification flags, not stored effects.
    public static short Apply(ushort mode, ushort threshold, ushort level, Span<byte> item, ref uint random)
    {
        if (item.Length < 10) throw new ArgumentException("Expected an item value and flag header.", nameof(item));
        short strength = 0;
        if ((mode & 1) == 0)
        {
            int range = level >= threshold ? 3 : level >= (threshold >> 1) ? 2 : 1;
            var step = OriginalRandomRules.Next(random, (ushort)(range * 2 + 1)); random = step.State;
            strength = (short)(step.Value - range);
            if (strength == 0) strength = 1;
            if ((mode & 6) != 0 && strength < 0) strength = (short)-strength;
            if ((mode & 8) != 0 && strength > 0) strength = (short)-strength;
        }
        if (strength < 0)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(item[2..], 0);
            item[9] = (byte)((item[9] & ~2) | 4);
        }
        else if (strength > 0)
        {
            uint value = BinaryPrimitives.ReadUInt32LittleEndian(item[2..]);
            uint increment = Math.Max(value / 10, 500u);
            for (int factor = strength * 2; factor > 0; factor--) value = unchecked(value + increment * (uint)factor);
            BinaryPrimitives.WriteUInt32LittleEndian(item[2..], value);
            item[9] = (byte)((item[9] & ~4) | 2);
        }
        return strength;
    }
}
