using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class SchedulerTurnSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[11]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0xbbf, 0xd73 - 0xbbf))) == "c6d005c78eb6906e71deb8f76493551c1e69837622f80923616c5f1db5b0964f", "Scheduler entity-loop source changed.");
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
            if (stop && elapsed != 0 && (ulong)clock + elapsed <= uint.MaxValue && (ulong)clock + 50 > uint.MaxValue) clock = 0xfffff000;
            var state = new SchedulerTurnState { Clock = clock, EntityStoragePresent = present, ActivityByte = 255 };
            state.Entities.AddRange(all); events.Clear(); int calls = 0;
            var result = SchedulerTurnRules.AdvanceEntities(state, elapsed, stop, entity =>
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
            }, () => { events.Add((1, 0, state.Clock)); return nearby; }, () => events.Add((2, 3, state.Clock)));
            BinaryPrimitives.WriteUInt32LittleEndian(output, state.Clock); output[4] = state.Phase; output[5] = state.ActivityByte;
            BinaryPrimitives.WriteUInt16LittleEndian(output[6..], result.Elapsed); BinaryPrimitives.WriteUInt16LittleEndian(output[8..], result.Activity);
            output[10] = state.EntityStoragePresent ? (byte)1 : (byte)0; output[11] = result.SkipCalendar ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt16LittleEndian(output[12..], (ushort)events.Count); hash.AppendData(output[..14]);
            BinaryPrimitives.WriteUInt16LittleEndian(output, (ushort)state.Entities.Count); hash.AppendData(output[..2]);
            foreach (var entity in all) { BinaryPrimitives.WriteUInt32LittleEndian(output, entity.NextAction); hash.AppendData(output[..4]); }
            foreach (var item in events)
            {
                output[0] = item.Kind; BinaryPrimitives.WriteUInt16LittleEndian(output[1..], item.Argument); BinaryPrimitives.WriteUInt32LittleEndian(output[3..], item.Clock); hash.AppendData(output[..7]);
            }
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "62b0b95ec830a722e9c67c6453d93f88d0dddb6a7c80f2305a492102c2cee0f7", "Scheduler entity-loop differs from native execution.");
        CheckNearWrapRefusal();
        CheckNearWrapEmptyRegistry();
        CheckNearWrapNoDueDefaults();
        CheckNearWrapDueDeadline();
        CheckPeriodicDeadline();
        CheckSleepingDeadlineSynchronization();
        CheckWakeRollCallbacks();
        CheckNearWrapClockOrbit();
        CheckInactiveHandlerEligibility(games[0]);
        Console.WriteLine("PASS episode-one scheduler entity loop: 4,096 native-derived cases and active/inactive/empty-registry wrap paths.");
    }
    static void CheckNearWrapRefusal()
    {
        var state = new SchedulerTurnState { Clock = 0xffffffd0, EntityStoragePresent = true, Phase = 2, ActivityByte = 7 };
        state.Entities.Add(new(1, 123)); int callbacks = 0; bool rejected = false;
        try
        {
            SchedulerTurnRules.AdvanceEntities(state, 30, true, _ => { callbacks++; return 0; }, () => { callbacks++; return 0; }, () => callbacks++);
        }
        catch (NotSupportedException error) when (error.Message.Contains("actor-present near-wrap", StringComparison.Ordinal)) { rejected = true; }
        Require(rejected && callbacks == 0 && state.Clock == 0xffffffd0 && state.Phase == 2 && state.ActivityByte == 7 &&
                state.Entities.Count == 1 && state.Entities[0].NextAction == 123,
            "Native near-wrap stepping refusal must be explicit and atomic.");
    }
    static void CheckNearWrapEmptyRegistry()
    {
        foreach (ushort nearby in new ushort[] { 0, 1 })
        {
            var state = new SchedulerTurnState { Clock = 0xffffffd0, EntityStoragePresent = true };
            int actorCalls = 0, nearbyCalls = 0, refreshCalls = 0;
            var result = SchedulerTurnRules.AdvanceEntities(state, 30, true, _ => { actorCalls++; return 0; },
                () => { nearbyCalls++; return nearby; }, () => refreshCalls++, nearbyStableWhenNoEntities: true);
            uint expectedClock = nearby == 0 ? 0x00000feeu : 0x00000002u;
            ushort expectedElapsed = nearby == 0 ? (ushort)30 : (ushort)50;
            Require(state.Clock == expectedClock && result.Elapsed == expectedElapsed && result.Activity == nearby &&
                    actorCalls == 0 && nearbyCalls == 1 && refreshCalls == 1,
                "Empty-registry near-wrap fast-forward differs from the native first-step and stable-neighborhood behavior.");
        }
    }
    static void CheckNearWrapNoDueDefaults()
    {
        const uint target = 0xffffffee;
        var state = new SchedulerTurnState { Clock = 0xffffffd0, EntityStoragePresent = true, StableEventSteppingHandlers = true };
        state.Entities.Add(new(1, target));
        int actorCalls = 0, nearbyCalls = 0, refreshCalls = 0;
        var result = SchedulerTurnRules.AdvanceEntities(state, 30, true, _ => { actorCalls++; return 0; },
            () => { nearbyCalls++; return 0; }, () => refreshCalls++, atomicCallbacks: true);
        Require(result.NativeSuccess && result.Elapsed == 30 && result.Activity == 0 && state.Clock == 0xfee &&
                state.Entities[0].NextAction == 0xfee && actorCalls == 1 && nearbyCalls == 1 && refreshCalls == 1,
            "Inactive default handlers due after the wrapped target must fast-forward with native clock rebasing.");
    }
    static void CheckNearWrapDueDeadline()
    {
        var state = new SchedulerTurnState { Clock = 0xffffffd0, EntityStoragePresent = true, StableEventSteppingHandlers = true };
        state.Entities.Add(new(1, 100));
        int actorCalls = 0, nearbyCalls = 0, refreshCalls = 0;
        var result = SchedulerTurnRules.AdvanceEntities(state, 30, true, entity =>
        {
            actorCalls++;
            if (state.Clock == 102) { entity.NextAction = 200; return (ushort)1; }
            return 0;
        }, () => { nearbyCalls++; return 0; }, () => refreshCalls++);
        Require(result.NativeSuccess && result.Elapsed == 150 && result.Activity == 1 && state.Clock == 102 &&
                state.Entities[0].NextAction == 200 && actorCalls == 2 && nearbyCalls == 2 && refreshCalls == 1,
            "Near-wrap fast-forward must invoke an awake actor at the first tick after its deadline.");
    }
    static void CheckPeriodicDeadline()
    {
        Require(WorldScheduler.NextTrollHealingDeadline(2, 22) == 52 && WorldScheduler.NextTrollHealingDeadline(52, 42) == 102 &&
                WorldScheduler.NextTrollHealingDeadline(65500, 65502) == 131050 && WorldScheduler.NextTrollHealingDeadline(2, 65534) is null &&
                WorldScheduler.NextTrollHealingDeadline(3, 65534) == 917503,
            "Troll healing deadlines must follow the reachable low-word clock orbit, including parity limits.");
        var state = new SchedulerTurnState { Clock = 0xffffffd0, EntityStoragePresent = true, StableEventSteppingHandlers = true };
        state.Entities.Add(new(1, 100)); List<uint> clocks = [];
        var result = SchedulerTurnRules.AdvanceEntities(state, 30, true, entity =>
        {
            clocks.Add(state.Clock);
            if (state.Clock == 2) entity.PeriodicDeadline = 23;
            else if (state.Clock == 52) entity.PeriodicDeadline = 53;
            return state.Clock == 102 ? (ushort)1 : (ushort)0;
        }, () => 0, () => { }, atomicCallbacks: true);
        Require(result.Activity == 1 && state.Clock == 102 && clocks.SequenceEqual(new uint[] { 2, 52, 102 }),
            "Event stepping must service periodic callbacks between actor deadlines.");
    }
    static void CheckNearWrapClockOrbit()
    {
        const uint target = 0xffffffee;
        ulong step = SchedulerTurnRules.FirstStepAtLeast(2, target);
        Require(step > 1 && SchedulerTurnRules.ClockAfterSteps(2, step) >= target &&
                SchedulerTurnRules.ClockAfterSteps(2, step - 1) < target &&
                SchedulerTurnRules.FirstStepAtLeast(2, uint.MaxValue) == ulong.MaxValue &&
                SchedulerTurnRules.FirstStepAtLeast(3, uint.MaxValue) != ulong.MaxValue,
            "Near-wrap modulo stepping must find the first reachable target tick and detect the unreachable parity case.");
    }
    static void CheckSleepingDeadlineSynchronization()
    {
        var state = new SchedulerTurnState { Clock = 0xffffffd0, EntityStoragePresent = true, StableEventSteppingHandlers = true };
        state.Entities.Add(new(1, 100) { SynchronizesDeadlineWhileSleeping = true });
        state.Entities.Add(new(2, 100)); List<uint> sleepingCallbacks = [];
        var result = SchedulerTurnRules.AdvanceEntities(state, 30, true, entity =>
        {
            if (entity.Id == 1) { sleepingCallbacks.Add(state.Clock); entity.NextAction = state.Clock; }
            return entity.Id == 2 && state.Clock == 102 ? (ushort)1 : (ushort)0;
        }, () => 0, () => { });
        Require(result.Activity == 1 && state.Clock == 102 && state.Entities[0].NextAction == 102 &&
                sleepingCallbacks.SequenceEqual(new uint[] { 2, 102 }),
            "Wake-suppressed sleepers must synchronize at the first relevant actor event.");

        state = new SchedulerTurnState { Clock = 0xffffffd0, EntityStoragePresent = true, StableEventSteppingHandlers = true };
        state.Entities.Add(new(1, uint.MaxValue) { SynchronizesDeadlineWhileSleeping = true }); sleepingCallbacks.Clear();
        result = SchedulerTurnRules.AdvanceEntities(state, 30, true, entity =>
        {
            sleepingCallbacks.Add(state.Clock); entity.NextAction = state.Clock; return 0;
        }, () => 0, () => { });
        Require(result.Activity == 0 && state.Clock == 0x00000fee && state.Entities[0].NextAction == 0x00000fee &&
                sleepingCallbacks.SequenceEqual(new uint[] { 2, 0xffffffee }),
            $"Wake-suppressed sleeper target sync differs: result={result.Activity}, clock={state.Clock:x8}, next={state.Entities[0].NextAction:x8}, callbacks={string.Join(',', sleepingCallbacks.Select(value => value.ToString("x8")))}.");
    }
    static void CheckWakeRollCallbacks()
    {
        var state = new SchedulerTurnState
        {
            Clock = 0xffffffd0, EntityStoragePresent = true, EveryTickCallbacksSupported = true
        };
        state.Entities.Add(new(1, 100)); List<uint> callbacks = [];
        var result = SchedulerTurnRules.AdvanceEntities(state, 30, true, entity =>
        {
            callbacks.Add(state.Clock); entity.NextAction = state.Clock;
            return state.Clock == 52 ? (ushort)1 : (ushort)0;
        }, () => 0, () => { });
        Require(result.Activity == 1 && state.Clock == 52 && state.Entities[0].NextAction == 52 &&
                callbacks.SequenceEqual(new uint[] { 2, 52 }),
            "RNG-eligible sleeping handlers must retain every 50-unit callback until activity or target.");
    }
    static void CheckInactiveHandlerEligibility(NeImage image)
    {
        foreach (byte species in new byte[] { 54, 74 })
            Require(EntityDataRecovery.HasInactiveTurnHandler(image, species), $"Recovered inactive species{species} turn handler was excluded from safe fast-forwarding.");
        foreach (byte species in new byte[] { 0, 17, 36, 55 })
            Require(!EntityDataRecovery.HasInactiveTurnHandler(image, species), $"Custom species{species} handler was incorrectly admitted to safe fast-forwarding.");
        Require(EntityDataRecovery.HasStableNoDueTurnHandler(image, 0) &&
                EntityDataRecovery.HasStableNoDueTurnHandler(image, 36) &&
                EntityDataRecovery.HasStableNoDueTurnHandler(image, 55) &&
                !EntityDataRecovery.HasStableNoDueTurnHandler(image, 17),
            "Only native-verified custom no-due handlers may be admitted to near-wrap fast-forwarding.");
        Require(EntityDataRecovery.HasEventSteppingHandler(image, 17), "The periodic Troll handler needs event-step integration.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
