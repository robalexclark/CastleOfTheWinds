namespace CastleOfTheWinds.Game;

public static class QuantitySelectionRules
{
    // Native1010:03fa parses a decimal prefix with unsigned32 wrap after the edit's255-byte text limit.
    public static uint Parse(string text)
    {
        ReadOnlySpan<char> value = text.AsSpan(0, Math.Min(text.Length, 255));
        int index = 0;
        while (index < value.Length && value[index] is ' ' or '\t') index++;
        bool negative = index < value.Length && value[index] == '-';
        if (index < value.Length && value[index] is '+' or '-') index++;
        uint result = 0;
        while (index < value.Length && value[index] is >= '0' and <= '9')
            result = unchecked(result * 10 + (uint)(value[index++] - '0'));
        return negative ? unchecked(0u - result) : result;
    }

    public static uint PortionPrice(uint price, uint quantity, uint available)
        => unchecked(price * quantity) / available;
}
