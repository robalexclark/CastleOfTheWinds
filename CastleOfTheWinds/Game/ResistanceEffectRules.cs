namespace CastleOfTheWinds.Game;

public readonly record struct ResistanceNotice(byte Kind, ushort Subject, ushort State, ushort Change, ushort Message, ushort Mode);
public readonly record struct ResistanceChange(short Value, ResistanceNotice Notice, bool InvalidateMap = false);

public static class ResistanceEffectRules
{
    // Episode I 1080:146c. Notice fields are original IDs, not formatted display text.
    public static ResistanceChange Change(ushort index, short current, short delta, ushort messageMode, ReadOnlySpan<ushort> messages)
    {
        if (index > 21) throw new ArgumentOutOfRangeException(nameof(index));
        if (messages.Length != 15) throw new ArgumentException("Expected the original 15 message-table words.", nameof(messages));
        short value = unchecked((short)(current + delta));
        ResistanceNotice notice = default;
        if (index <= 6)
        {
            ushort state = current > 0 || (current == 0 && delta > 0) ? (ushort)0x354 : (ushort)0x353;
            ushort change = unchecked((short)(current * delta)) < 0 ? (ushort)0x35e : (ushort)0x35f;
            notice = new(1, messages[4 + index], state, change, 0, messageMode);
        }
        else
        {
            int group = index switch { 11 => 0, 12 => 1, 13 => 2, 21 => 3, _ => -1 };
            if (group >= 0)
            {
                if (current == 0 && delta > 0) notice = new(2, 0, 0, 0, messages[group], messageMode);
                else if (value == 0) notice = new(2, 0, 0, 0, messages[11 + group], messageMode);
            }
        }
        return new(value, notice);
    }

    // Selected 1080:070a branches; other effect types fail explicitly.
    public static ResistanceChange Apply(ushort type, ushort parameter, ushort reverse, ushort messageMode,
        Span<short> values, ReadOnlySpan<ushort> messages)
    {
        if (values.Length != 22) throw new ArgumentException("Expected 22 raw resistance/effect words.", nameof(values));
        int index = type switch
        {
            >= 35 and <= 45 => type - 35,
            61 => 16, 62 => 11, 63 => 19, 70 => 15, 71 => 18, 72 => 17, 73 => 20, 93 => 21, 101 => 14,
            _ => throw new NotSupportedException($"Effect type {type} is not a recovered resistance update.")
        };
        short delta = type == 101 ? unchecked((short)-values[index]) : reverse == 0
            ? unchecked((short)parameter) : unchecked((short)-(short)parameter);
        var result = Change((ushort)index, values[index], delta, messageMode, messages) with { InvalidateMap = type is 73 or 93 };
        values[index] = result.Value;
        return result;
    }
}
