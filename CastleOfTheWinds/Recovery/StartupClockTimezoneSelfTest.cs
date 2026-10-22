using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class StartupClockTimezoneSelfTest
{
    public static void Run()
    {
        using var fixture = JsonDocument.Parse(File.ReadAllText("evidence/ghidra/startup-timezone-oracle-episode-1.json"));
        int count = 0;
        foreach (var item in fixture.RootElement.GetProperty("cases").EnumerateArray())
        {
            string? value = item.GetProperty("tz").ValueKind == JsonValueKind.Null ? null : item.GetProperty("tz").GetString();
            var zone = StartupClockRules.ParseTimeZone(value);
            int offset = item.GetProperty("offsetSeconds").GetInt32();
            bool daylight = item.GetProperty("hasDaylight").GetBoolean();
            if (zone.OffsetSeconds != offset || zone.HasDaylight != daylight)
                throw new InvalidDataException($"Native TZ parse differs for '{value ?? "<unset>"}'.");
            var date = item.GetProperty("date").EnumerateArray().Select(part => part.GetInt32()).ToArray();
            uint seed = StartupClockRules.ToSeed(date[0], date[1], date[2], date[3], date[4], date[5], zone);
            if (seed != item.GetProperty("seed").GetUInt32())
                throw new InvalidDataException($"Native TZ seed differs for '{value ?? "<unset>"}'.");
            count++;
        }
        bool rejected = false;
        try { StartupClockRules.ParseTimeZone("A"); }
        catch (ArgumentException) { rejected = true; }
        if (!rejected) throw new InvalidDataException("A short TZ prefix that native code would overread was not refused.");
        Console.WriteLine($"PASS startup TZ parsing: {count} native parser/seed cases, including offset signs, suffix detection and US DST boundaries.");
    }
}
