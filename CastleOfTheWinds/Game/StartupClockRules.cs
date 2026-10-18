namespace CastleOfTheWinds.Game;

public static class StartupClockRules
{
    static ReadOnlySpan<short> MonthOffsets => [-1, 30, 58, 89, 119, 150, 180, 211, 242, 272, 303, 333];

    // Episode I 1010:0846 compares month/day on the two date reads; only hour23 keeps the first date.
    public static uint Sample(Func<DateTime> readLocalClock)
    {
        ArgumentNullException.ThrowIfNull(readLocalClock);
        var first = readLocalClock(); var time = readLocalClock(); var last = readLocalClock();
        var date = (first.Month != last.Month || first.Day != last.Day) && time.Hour == 23 ? first : last;
        return ToSeed(date.Year, date.Month, date.Day, time.Hour, time.Minute, time.Second);
    }

    // Episode I 1010:201c/28ba, shipped TZ defaults: +28800 seconds and the original US DST calendar.
    public static uint ToSeed(int year, int month, int day, int hour, int minute, int second)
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
        bool daylight = month is > 4 and < 10;
        if (month is 4 or 10)
        {
            int boundary = (month == 4 ? year >= 1987 ? 96 : 119 : 303) + (leap ? 1 : 0);
            boundary -= (y * 365 + (y - 1) / 4 + boundary + 1) % 7;
            daylight = month == 4 ? dayOfYear > boundary || dayOfYear == boundary && hour >= 2
                : dayOfYear < boundary || dayOfYear == boundary && hour < 1;
        }
        long days = y * 365 + (y - 1) / 4 + dayOfYear + 1;
        return unchecked((uint)(((days * 24 + hour) * 60 + minute) * 60 + second + 28800 - (daylight ? 3600 : 0)));
    }
}
