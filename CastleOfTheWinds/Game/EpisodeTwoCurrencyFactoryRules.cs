using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoCurrencyFactoryRules
{
    // Episode II 1058:1fac/20aa; its denomination bounds and random state differ from Episode I.
    public static byte[] Create(int denomination, ushort level, ReadOnlySpan<byte> data,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (denomination is < 0 or > 4) throw new ArgumentOutOfRangeException(nameof(denomination));
        if (data.Length < 0x4d68 || definitions.Length < 0x20a0)
            throw new ArgumentException("Expected the complete Episode Two data and currency tables.");
        int effectiveLevel = Math.Min((int)level, 16);
        if (denomination == 0)
        {
            ushort selected = EpisodeTwoLevelSelectionRules.Select(0, definitions.Slice(0x167, 10),
                (ushort)effectiveLevel, ref random);
            denomination = selected == 0 ? 1 : selected;
        }
        int rolls = Math.Max(1, effectiveLevel - (definitions[0x167 + denomination] - 1));
        ushort bound = BinaryPrimitives.ReadUInt16LittleEndian(definitions[(0x2096 + denomination * 2)..]);
        uint quantity = 0;
        if (bound != 0)
            for (int i = 0; i < rolls; i++)
            {
                RandomStep step = EpisodeTwoRandomRules.Next(random, bound);
                random = step.State;
                quantity = unchecked(quantity + step.Value + 1u);
            }
        int factor = unchecked(100 - Word(data, 0x4d66) * Word(data, 0x00a8));
        quantity = unchecked(quantity * (uint)factor) / 100;
        var item = QuantityItemRules.Create(denomination, quantity == 0 ? 1u : quantity);
        item[10] = 0x10;
        return item;
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
