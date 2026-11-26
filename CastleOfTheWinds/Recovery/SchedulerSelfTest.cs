using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class SchedulerSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[11]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0xd73, 0xf36 - 0xd73))) ==
            "19c1ba90a3cff6d232bfafd34870cf1166975eec2f8fe1645c093e3390bb5c22", "Scheduler cadence source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(seed * 1664525 + 1013904223); return (int)((seed >> 8) % n); }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var events = new List<(SchedulerEvent Kind, ushort Argument)>();
        byte[] output = new byte[24];
        for (int test = 0; test < 8192; test++)
        {
            var state = new SchedulerState
            {
                Day = (byte)Rand(256), Hour = (byte)Rand(24), TenMinutes = (byte)Rand(6), Minute = (byte)Rand(10),
                FiveSeconds = (byte)Rand(12), Second = (byte)Rand(5), Fraction = (byte)Rand(10)
            };
            ushort elapsed = (ushort)Rand(65536);
            state.Health = unchecked((short)Rand(65536)); state.MaximumHealth = unchecked((short)Rand(65536));
            state.Mana = unchecked((short)Rand(65536)); state.MaximumMana = unchecked((short)Rand(65536));
            state.Flags = (byte)Rand(256); state.SpawnBase = (ushort)Rand(65536); state.SpawnLevel = (ushort)Rand(65536);
            state.EntityCount = (ushort)Rand(65536);
            ushort random = (ushort)Rand(2), revisionChange = (ushort)Rand(2), spawnGrowth = (ushort)Rand(256);
            events.Clear();
            bool changed = SchedulerRules.AdvanceCalendar(state, elapsed, (kind, argument) =>
            {
                events.Add((kind, argument));
                if (kind is SchedulerEvent.PlayerExpiry or SchedulerEvent.WorldExpiry)
                    state.QueueRevision = unchecked((ushort)(state.QueueRevision + revisionChange));
                if (kind == SchedulerEvent.Spawn)
                {
                    Require((state.Flags & 128) != 0, "Spawn flag missing during callback.");
                    state.EntityCount = unchecked((ushort)(state.EntityCount + spawnGrowth));
                }
            }, () => random);
            output[0] = state.Day; output[1] = state.Hour; output[2] = state.TenMinutes; output[3] = state.Minute;
            output[4] = state.FiveSeconds; output[5] = state.Second; output[6] = state.Fraction;
            BinaryPrimitives.WriteInt16LittleEndian(output.AsSpan(7), state.Health);
            BinaryPrimitives.WriteInt16LittleEndian(output.AsSpan(9), state.MaximumHealth);
            BinaryPrimitives.WriteInt16LittleEndian(output.AsSpan(11), state.Mana);
            BinaryPrimitives.WriteInt16LittleEndian(output.AsSpan(13), state.MaximumMana);
            output[15] = state.Flags;
            BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(16), state.EntityCount);
            BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(18), state.QueueRevision);
            BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(20), changed ? (ushort)1 : (ushort)0);
            BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(22), (ushort)events.Count);
            hash.AppendData(output);
            foreach (var (kind, argument) in events)
            {
                output[0] = (byte)kind;
                BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(1), argument);
                hash.AppendData(output.AsSpan(0, 3));
            }
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "e4d6088ce6b21672525f26bd5c6182c1d564afd5707dcf311bb9bab232521fc3", "Scheduler cadence differs from native execution.");
        var pausedCalendar = new SchedulerState { Fraction=9, Second=4, FiveSeconds=11, Health=1, MaximumHealth=1, QueueRevision=1 };
        var pausedEvents = new List<SchedulerEvent>();
        bool paused = false; Func<bool>? resume = null;
        _ = SchedulerRules.AdvanceCalendar(pausedCalendar, 1, (kind, _) =>
        {
            pausedEvents.Add(kind);
            if (kind is SchedulerEvent.PlayerExpiry or SchedulerEvent.WorldExpiry) paused = true;
        }, () => 0, () => paused, continuation => resume = continuation);
        Require(pausedEvents.SequenceEqual(new[] {SchedulerEvent.FastEffects,SchedulerEvent.PlayerExpiry}),
            "Calendar advanced world effects before its player callback returned.");
        paused = false; pausedCalendar.QueueRevision = 0; _ = resume!();
        Require(pausedEvents.SequenceEqual(new[] {SchedulerEvent.FastEffects,SchedulerEvent.PlayerExpiry,SchedulerEvent.WorldExpiry}),
            "Calendar did not retain a second suspension inside world expiry.");
        paused = false;
        Require(resume!() && pausedCalendar.Minute == 1 && pausedEvents.SequenceEqual(new[] {
            SchedulerEvent.FastEffects,SchedulerEvent.PlayerExpiry,SchedulerEvent.WorldExpiry,SchedulerEvent.SlowEffects}),
            "Calendar replayed a returned callback or lost Rune revision/carry across nested suspension.");
        var timedCalendar = new SchedulerState { Fraction=9, Second=4, FiveSeconds=11, Health=1, MaximumHealth=3, QueueRevision=1 };
        var timedEvents = new List<SchedulerEvent>();
        bool timedPaused = false; Func<bool>? resumeTimed = null;
        _ = SchedulerRules.AdvanceCalendar(timedCalendar, 1, (kind, _) =>
        {
            timedEvents.Add(kind);
            if (kind is SchedulerEvent.FastEffects or SchedulerEvent.SlowEffects) timedPaused = true;
        }, () => 0, () => timedPaused, continuation => resumeTimed = continuation);
        Require(timedEvents.SequenceEqual(new[] { SchedulerEvent.FastEffects }) && timedCalendar.FiveSeconds == 11 && timedCalendar.Health == 1,
            "Calendar crossed the five-second carry before its fast-list callback returned.");
        // The revision baseline belongs after the fast callback, including its modal continuation.
        timedCalendar.QueueRevision = 7; timedPaused = false;
        Require(!resumeTimed!() && timedEvents.SequenceEqual(new[] {
            SchedulerEvent.FastEffects, SchedulerEvent.PlayerExpiry, SchedulerEvent.WorldExpiry, SchedulerEvent.SlowEffects }) &&
            timedCalendar.Minute == 0 && timedCalendar.Health == 1,
            "Calendar replayed fast effects or recovered health before its slow-list callback returned.");
        timedPaused = false;
        Require(!resumeTimed!() && timedCalendar.Minute == 1 && timedCalendar.Health == 2 && timedEvents.SequenceEqual(new[] {
            SchedulerEvent.FastEffects, SchedulerEvent.PlayerExpiry, SchedulerEvent.WorldExpiry, SchedulerEvent.SlowEffects, SchedulerEvent.RefreshHealth }),
            "Calendar lost its post-fast revision baseline or replayed a timed list after suspension.");
        bool rejected = false;
        try { SchedulerRules.AdvanceCalendar(new SchedulerState { Hour = 24 }, 1, (_, _) => { }, () => 0); }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "Unnormalized scheduler calendar accepted.");
        Console.WriteLine("PASS episode-one scheduler cadence: 8,192 calendar, effect order, regeneration and spawn cases match original instructions.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
