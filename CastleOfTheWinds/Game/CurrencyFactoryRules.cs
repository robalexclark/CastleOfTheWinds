using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class CurrencyFactoryRules
{
    public static byte[] CreateRandom(ushort mode, ushort level, ushort priceLevel, ushort discount,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x20ce) throw new ArgumentException("Expected original currency generation tables.", nameof(definitions));
        ushort denomination = LevelSelectionRules.Select(mode, (ushort)Math.Min((int)level, 6), definitions.Slice(0x167, 10), ref random);
        return Create(denomination == 0 ? 1 : denomination, level, priceLevel, discount, definitions, ref random);
    }

    // Episode I 1070:1fda fixed currency subtype path, after successful1068:0000(1) allocation.
    public static byte[] Create(int denomination, ushort level, ushort priceLevel, ushort discount,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (denomination is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(denomination));
        if (definitions.Length < 0x20ce) throw new ArgumentException("Expected original currency generation tables.", nameof(definitions));
        int rolls = Math.Max(1, Math.Min((int)level, 6) - (definitions[0x167 + denomination] - 1));
        ushort bound = BinaryPrimitives.ReadUInt16LittleEndian(definitions[(0x20c4 + denomination * 2)..]); uint quantity = 0;
        if (bound != 0) for (int i = 0; i < rolls; i++)
        {
            var step = OriginalRandomRules.Next(random, bound); random = step.State; quantity = unchecked(quantity + step.Value + 1u);
        }
        ushort factor = unchecked((ushort)(100 - discount * priceLevel));
        quantity = unchecked(quantity * factor) / 100;
        var item = QuantityItemRules.Create(denomination, quantity == 0 ? 1u : quantity); item[10] = 0x10; return item;
    }
}
