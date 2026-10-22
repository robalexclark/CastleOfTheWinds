namespace CastleOfTheWinds.Game;

public readonly record struct StartupTimeZone(int OffsetSeconds, bool HasDaylight);

public static class StartupClockRules
{
    static ReadOnlySpan<short> MonthOffsets => [-1, 30, 58, 89, 119, 150, 180, 211, 242, 272, 303, 333];
    public static StartupTimeZone CompiledDefault => new(28800, true);

    // Episode I 1010:27b6 parses only the numeric offset and whether a suffix exists; 28ba keeps its US DST calendar.
    public static StartupTimeZone ParseTimeZone(string? value)
    {
        if (string.IsNullOrEmpty(value)) return CompiledDefault;
        int nul = value.IndexOf('\0');
        ReadOnlySpan<char> text = nul < 0 ? value.AsSpan() : value.AsSpan(0, nul);
        if (text.IsEmpty) return CompiledDefault;
        if (text.Length < 3) throw new ArgumentException("Native TZ parsing requires a three-character prefix.", nameof(value));

        int cursor = 3;
        bool negative = cursor < text.Length && text[cursor] == '-';
        if (negative) cursor++;
        uint seconds = unchecked((uint)(ushort)Atoi16(text[cursor..]) * 3600u);
        while (cursor < text.Length && (text[cursor] == '+' || IsDigit(text[cursor]))) cursor++;
        if (cursor < text.Length && text[cursor] == ':')
        {
            short minute = Atoi16(text[++cursor..]);
            seconds = unchecked(seconds + (uint)(ushort)minute * 60u);
            while (cursor < text.Length && IsDigit(text[cursor])) cursor++;
            if (cursor < text.Length && text[cursor] == ':')
            {
                short second = Atoi16(text[++cursor..]);
                seconds = unchecked(seconds + (ushort)second);
                while (cursor < text.Length && IsDigit(text[cursor])) cursor++;
            }
        }
        if (negative) seconds = unchecked(0u - seconds);
        return new(unchecked((int)seconds), cursor < text.Length && text[cursor] != '\0');
    }

    static short Atoi16(ReadOnlySpan<char> text)
    {
        int cursor = 0;
        while (cursor < text.Length && text[cursor] is ' ' or '\t') cursor++;
        bool negative = cursor < text.Length && text[cursor] == '-';
        if (cursor < text.Length && text[cursor] is '-' or '+') cursor++;
        short value = 0;
        while (cursor < text.Length && IsDigit(text[cursor])) value = unchecked((short)(value * 10 + text[cursor++] - '0'));
        return negative ? unchecked((short)-value) : value;
    }

    static bool IsDigit(char value) => value is >= '0' and <= '9';

    // Episode I 1010:0846 compares month/day on the two date reads; only hour23 keeps the first date.
    public static uint Sample(Func<DateTime> readLocalClock, StartupTimeZone? timeZone = null)
    {
        ArgumentNullException.ThrowIfNull(readLocalClock);
        var first = readLocalClock(); var time = readLocalClock(); var last = readLocalClock();
        var date = (first.Month != last.Month || first.Day != last.Day) && time.Hour == 23 ? first : last;
        return ToSeed(date.Year, date.Month, date.Day, time.Hour, time.Minute, time.Second, timeZone);
    }

    // Episode I 1010:201c/28ba adds the parsed offset and applies its original US DST calendar when enabled.
    public static uint ToSeed(int year, int month, int day, int hour, int minute, int second, StartupTimeZone? timeZone = null)
    {
        if (year is < 1980 or > 2099) throw new ArgumentOutOfRangeException(nameof(year));
        if (month is < 1 or > 12) throw new ArgumentOutOfRangeException(nameof(month));
        if (day < 1 || day > DateTime.DaysInMonth(year, month)) throw new ArgumentOutOfRangeException(nameof(day));
        if (hour is < 0 or > 23) throw new ArgumentOutOfRangeException(nameof(hour));
        if (minute is < 0 or > 59) throw new ArgumentOutOfRangeException(nameof(minute));
        if (second is < 0 or > 59) throw new ArgumentOutOfRangeException(nameof(second));
        int y = year - 1900;
        bool leap = (y & 3) == 0;
        int dayOfYear = day + MonthOffsets[month - 1] + (leap && month > 2 ? 1 : 0);
        var zone = timeZone ?? CompiledDefault;
        bool daylight = zone.HasDaylight && month is > 4 and < 10;
        if (month is 4 or 10)
        {
            int boundary = (month == 4 ? year >= 1987 ? 96 : 119 : 303) + (leap ? 1 : 0);
            boundary -= (y * 365 + (y - 1) / 4 + boundary + 1) % 7;
            daylight = zone.HasDaylight && (month == 4 ? dayOfYear > boundary || dayOfYear == boundary && hour >= 2
                : dayOfYear < boundary || dayOfYear == boundary && hour < 1);
        }
        long days = y * 365 + (y - 1) / 4 + dayOfYear + 1;
        return unchecked((uint)(((days * 24 + hour) * 60 + minute) * 60 + second + zone.OffsetSeconds - (daylight ? 3600 : 0)));
    }
}
