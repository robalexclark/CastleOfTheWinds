using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class SchedulerCompleteSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[11]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0xbbf, 0xf49 - 0xbbf))) == "e8c152a461ee28038be4f7072d93974d381c50420b100687022c081a14df920d", "Scheduler entity-loop source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        uint[] clocks = [0, 65530, 0xffffefff, 0xfffff000, 0xfffff001, 0xfffffff0, 0x12345678];
        ushort[] durations = [0, 1, 49, 50, 51, 100, 501];
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[16];
        var events = new List<(byte Kind, ushort Argument, uint Clock)>();
        for (int test = 0; test < 4096; test++)
        {
            uint clock = clocks[Rand(clocks.Length)]; ushort elapsed = durations[Rand(durations.Length)];
            bool stop = Rand(2) != 0; int n = Rand(9); bool present = n != 0 || Rand(2) != 0;
            ushort nearby = (ushort)Rand(2); int acted = Rand(10), death = Rand(10), mutation = Rand(4);
            var all = new ScheduledEntity[n];
            for (int i = 0; i < n; i++) all[i] = new((ushort)(i + 1), (uint)(Rand(65536) | (Rand(65536) << 16)));
            var calendar = new SchedulerState { Day = (byte)Rand(256), Hour = (byte)Rand(24), TenMinutes = (byte)Rand(6),
                Minute = (byte)Rand(10), FiveSeconds = (byte)Rand(12), Second = (byte)Rand(5), Fraction = (byte)Rand(10),
                Health = 9, MaximumHealth = 10, Mana = 4, MaximumMana = 5, Flags = 0x40 };
            if (stop && elapsed != 0 && (ulong)clock + elapsed <= uint.MaxValue && (ulong)clock + 50 > uint.MaxValue) clock = 0xfffff000;
            var state = new SchedulerTurnState { Clock = clock, EntityStoragePresent = present, ActivityByte = 255 };
            state.Entities.AddRange(all); events.Clear(); int calls = 0;
            var result = SchedulerRules.Advance(state, calendar, elapsed, stop, entity =>
            {
                events.Add((0, entity.Id, state.Clock)); ushort value = entity.Id == acted ? (ushort)1 : (ushort)0;
                if (entity.Id == death) state.Phase = 4;
                if (calls == 0 && mutation != 0)
                {
                    if (mutation == 1) state.Entities.Clear();
                    else if (mutation == 2) state.EntityStoragePresent = false;
                    else state.Entities.RemoveAt(state.Entities.Count - 1);
                    value |= 2;
                }
                calls++; return value;
            }, () => { events.Add((1, 0, state.Clock)); return nearby; }, (kind, argument) =>
            {
                if (kind == SchedulerEvent.RefreshClock) events.Add((2, 3, state.Clock));
                else events.Add(((byte)((byte)kind + 4), kind is SchedulerEvent.FastEffects or SchedulerEvent.PlayerExpiry or SchedulerEvent.WorldExpiry or SchedulerEvent.SlowEffects ? argument : (ushort)0, state.Clock));
            }, () => 0, () => events.Add((3, 0, state.Clock)));
            BinaryPrimitives.WriteUInt32LittleEndian(output, state.Clock); output[4] = state.Phase; output[5] = state.ActivityByte;
            BinaryPrimitives.WriteUInt16LittleEndian(output[6..], result.Elapsed); BinaryPrimitives.WriteUInt16LittleEndian(output[8..], result.Activity);
            output[10] = state.EntityStoragePresent ? (byte)1 : (byte)0; output[11] = result.NativeResult ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt16LittleEndian(output[12..], (ushort)events.Count); hash.AppendData(output[..14]);
            byte[] calendarBytes = [calendar.Day, calendar.Hour, calendar.TenMinutes, calendar.Minute, calendar.FiveSeconds, calendar.Second, calendar.Fraction]; hash.AppendData(calendarBytes);
            BinaryPrimitives.WriteInt16LittleEndian(output, calendar.Health); BinaryPrimitives.WriteInt16LittleEndian(output[2..], calendar.MaximumHealth);
            BinaryPrimitives.WriteInt16LittleEndian(output[4..], calendar.Mana); BinaryPrimitives.WriteInt16LittleEndian(output[6..], calendar.MaximumMana); output[8] = calendar.Flags; hash.AppendData(output[..9]);
            BinaryPrimitives.WriteUInt16LittleEndian(output, (ushort)state.Entities.Count); hash.AppendData(output[..2]);
            foreach (var entity in all) { BinaryPrimitives.WriteUInt32LittleEndian(output, entity.NextAction); hash.AppendData(output[..4]); }
            foreach (var item in events)
            {
                output[0] = item.Kind; BinaryPrimitives.WriteUInt16LittleEndian(output[1..], item.Argument); BinaryPrimitives.WriteUInt32LittleEndian(output[3..], item.Clock); hash.AppendData(output[..7]);
            }
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "12f8dcaf9a75c9e2a3e8373bcee2d10dcdec371916a058836fd1813aa411a924", "Scheduler entity-loop differs from native execution.");
        Console.WriteLine("PASS episode-one complete scheduler: 4,096 native entity/calendar/event-order/return cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
