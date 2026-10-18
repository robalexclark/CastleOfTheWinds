using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ClockSamplingSelfTest
{
    public static void Run()
    {
        uint random = 0x12345678;
        uint Rand() => random = unchecked(1664525 * random + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var output = new byte[8];
        for (int test = 0; test < 8192; test++)
        {
            int year = 1981 + (int)(Rand() % 118), month = 1 + (int)(Rand() % 12), day = 1 + (int)(Rand() % DateTime.DaysInMonth(year, month));
            int hour = (int)(Rand() % 24), minute = (int)(Rand() % 60), second = (int)(Rand() % 60);
            var first = new DateTime(year, month, day); var time = first.AddHours(hour).AddMinutes(minute).AddSeconds(second); var last = first;
            switch (test % 8)
            {
                case 1: time = first.AddHours(23).AddMinutes(59).AddSeconds(59); last = first.AddDays(1); break;
                case 2: time = first; last = first.AddDays(1); break;
                case 3: time = first.AddHours(23).AddMinutes(minute).AddSeconds(second); last = new(year + 1, month, Math.Min(day, DateTime.DaysInMonth(year + 1, month))); break;
                case 4: time = first.AddHours(22).AddMinutes(minute).AddSeconds(second); last = first.AddDays(1); break;
                case 5: time = first.AddHours(23).AddMinutes(minute).AddSeconds(second); last = first.AddDays(-1); break;
                case 6: time = first.AddMinutes(minute).AddSeconds(second); last = first.AddDays(-1); break;
            }
            DateTime[] samples = [first, time, last]; int reads = 0;
            uint seed = StartupClockRules.Sample(() => samples[reads++]);
            if (reads != 3) throw new InvalidDataException("Clock sampling order differs from original DOS reads.");
            BinaryPrimitives.WriteUInt32LittleEndian(output, seed);
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(4), test % 2 == 0 ? seed : 0x04030201);
            hash.AppendData(output);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "b6bb41507f80bb00620dd58dfd44ee71faf84223c8e64badee596bdf5fdb748b")
            throw new InvalidDataException("Original date/time/date sampling and clock seed conversion differ.");
        Console.WriteLine("PASS clock sampling: 8,192 native0846/201c date-time-date, midnight/reversed date and year-only comparison cases, exact shipped calendar/DST seeds.");
    }
}
