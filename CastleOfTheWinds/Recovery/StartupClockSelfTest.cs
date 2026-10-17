using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class StartupClockSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[2]); var data = games[0].Data(games[0].Segments[31]);
        Require(Hash(code) == "c9fe3e2e34a439527525e4e5dace42e8e341393abd714626567e17eec114bd1c", "Startup clock code changed.");
        Require(Hash(data.AsSpan(0x9ac, 0x9d2 - 0x9ac)) == "06847397531dd95cda2b0d44d6b7def990c86ebd1aa47ea7557e5707af7a8e01", "Startup clock defaults changed.");
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int count = 0;
        void Check(int year, int month, int day, int hour, int minute, int second)
        {
            Span<byte> result = stackalloc byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(result, StartupClockRules.ToSeed(year, month, day, hour, minute, second)); digest.AppendData(result); count++;
        }
        foreach (int year in Enumerable.Range(1980, 120))
            foreach (int month in new[] { 4, 10 })
                for (int day = 1; day <= DateTime.DaysInMonth(year, month); day++)
                    foreach (var time in new[] { (0, 59, 59), (1, 0, 0), (1, 59, 59), (2, 0, 0), (23, 59, 59) })
                        Check(year, month, day, time.Item1, time.Item2, time.Item3);
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        for (int i = 0; i < 4096; i++)
        {
            int year = 1980 + (int)(Rand() % 120), month = 1 + (int)(Rand() % 12), day = 1 + (int)(Rand() % DateTime.DaysInMonth(year, month));
            Check(year, month, day, (int)(Rand() % 24), (int)(Rand() % 60), (int)(Rand() % 60));
        }
        Require(count == 40696 && Convert.ToHexStringLower(digest.GetHashAndReset()) == "d6b57b3824ba58a77aa1e617a2ff9b6964fe95124b3bcea96fee36a322656209", "Startup seed conversion differs from native clock/DST execution.");
        foreach (var invalid in new[] { (1979, 1, 1, 0, 0, 0), (2100, 1, 1, 0, 0, 0), (2000, 13, 1, 0, 0, 0), (2001, 2, 29, 0, 0, 0), (2000, 1, 1, 24, 0, 0), (2000, 1, 1, 0, 60, 0), (2000, 1, 1, 0, 0, 60) })
        {
            bool rejected = false;
            try { StartupClockRules.ToSeed(invalid.Item1, invalid.Item2, invalid.Item3, invalid.Item4, invalid.Item5, invalid.Item6); } catch (ArgumentOutOfRangeException) { rejected = true; }
            Require(rejected, "Invalid startup clock input accepted.");
        }
        Console.WriteLine("PASS episode-one startup clock: 40,696 native calendar/default timezone/DST conversion cases across 1980..2099.");
    }
    static string Hash(ReadOnlySpan<byte> data) => Convert.ToHexStringLower(SHA256.HashData(data));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
