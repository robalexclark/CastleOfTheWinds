using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ExpiringEffectSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[16]);
        Require(Hash(code.AsSpan(0xf, 0x197 - 0xf)) == "8d4d66d8843ead27ed1ab29b05c47bf56d8a7d9be2a292d29bd6943933744fa0", "Expiring insertion source changed.");
        Require(Hash(code.AsSpan(0x2f3, 0x326 - 0x2f3)) == "043142c3d8e929ac2f46ecdb7385be52c9f3be6be9bfb26cd8d516db1687cd1c", "Expiry advance source changed.");
        Require(Hash(code.AsSpan(0x332, 0x3df - 0x332)) == "f091f510b15904313fd4e342733aa2f02edb3d6629b0e3a70745d1e077bd4de9", "Expiry dequeue source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        ushort[] durations = [0, 1, 2, 255, 32768, 65535];
        TimedEffect Record() => new(durations[Rand(6)], (ushort)Rand(65536), (ushort)Rand(65536), (ushort)Rand(65536), (ushort)Rand(65536));
        List<TimedEffect> Pending() => Enumerable.Range(0, Rand(9)).Select(_ => Record()).ToList();
        using var insert = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int test = 0; test < 4096; test++)
        {
            var current = Record();
            var pending = Pending();
            bool present = pending.Count != 0 || Rand(2) != 0;
            _ = Rand(2); // Logical state does not expose native allocated capacity.
            var effect = Record();
            ExpiringEffectRules.Insert(ref current, pending, effect);
            AppendState(insert, current, pending, present || pending.Count != 0);
        }
        Require(Convert.ToHexStringLower(insert.GetHashAndReset()) == "85477e3de5275846b6ef1df342cea32be3e0addc37824192edbe5ae30f3672ff", "Relative-delay insertion differs from native execution.");
        seed = 0x12345678;
        using var expiry = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var invocations = new List<TimedEffect>();
        Span<byte> output = stackalloc byte[3];
        for (int test = 0; test < 4096; test++)
        {
            var current = Record();
            var pending = Pending();
            ushort elapsed = durations[Rand(6)];
            bool present = pending.Count != 0;
            invocations.Clear();
            bool released = ExpiringEffectRules.Advance(ref current, pending, elapsed, invocations.Add);
            AppendState(expiry, current, pending, present && !released);
            output[0] = released ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt16LittleEndian(output[1..], (ushort)invocations.Count);
            expiry.AppendData(output);
            foreach (var invocation in invocations) AppendRecord(expiry, invocation);
        }
        Require(Convert.ToHexStringLower(expiry.GetHashAndReset()) == "042e3f14956d593b2592f9074126a7d3037d79bb054858e74681c4206fd724d6", "Relative-delay expiry differs from native execution.");
        var suspendedCurrent = new TimedEffect(2, 10, 0, 0, 0);
        var suspendedPending = new List<TimedEffect> { new(3, 11, 0, 0, 0), new(0, 12, 0, 0, 0) };
        var resumedInvocations = new List<ushort>();
        bool suspensionUsed = false;
        bool releasedAtPause = ExpiringEffectRules.Advance(ref suspendedCurrent, suspendedPending, 10,
            effect => resumedInvocations.Add(effect.Type), () => !suspensionUsed && (suspensionUsed = true),
            false, out ushort remaining, out bool suspended, out bool resumeCurrent);
        Require(suspended && !releasedAtPause && resumeCurrent && remaining == 8 && suspendedCurrent.Type == 10 && suspendedCurrent.Remaining == 0 &&
            suspendedPending.Count == 2 && resumedInvocations.SequenceEqual(new ushort[] { 10 }), "Expiry suspension promoted or removed a successor before callback return.");
        bool releasedAfterResume = ExpiringEffectRules.Advance(ref suspendedCurrent, suspendedPending, remaining,
            effect => resumedInvocations.Add(effect.Type), null, resumeCurrent, out _, out _, out _);
        Require(releasedAfterResume && resumedInvocations.SequenceEqual(new ushort[] { 10, 11, 12 }), "Expiry resume changed callback order or lost elapsed time.");
        suspendedCurrent = new(1, 20, 0, 0, 0); suspendedPending = [new(0, 21, 0, 0, 0)]; resumedInvocations.Clear(); suspensionUsed = false;
        _ = ExpiringEffectRules.Advance(ref suspendedCurrent, suspendedPending, 1, effect => resumedInvocations.Add(effect.Type),
            () => !suspensionUsed && (suspensionUsed = true), false, out remaining, out suspended, out resumeCurrent);
        _ = ExpiringEffectRules.Advance(ref suspendedCurrent, suspendedPending, remaining, effect => resumedInvocations.Add(effect.Type),
            null, resumeCurrent, out _, out _, out _);
        Require(resumedInvocations.SequenceEqual(new ushort[] { 20, 21 }), "Zero-delay expiry did not resume at the same timestamp.");
        var replacedCurrent = new TimedEffect(1, 30, 0, 0, 0);
        var replacedInvocations = new List<ushort>();
        _ = ExpiringEffectRules.Advance(ref replacedCurrent, [], 4, effect =>
        {
            replacedInvocations.Add(effect.Type);
            if (effect.Type == 30) replacedCurrent = new(2, 31, 0, 0, 0);
        });
        Require(replacedInvocations.SequenceEqual(new ushort[] {30,31}) && replacedCurrent.Remaining == 0,
            "Native02e4 residual time did not advance a callback-installed current record after0332 returned with no pending list.");
        var guarded = new TimedEffect(1, 2, 3, 4, 5);
        bool rejected = false;
        try { ExpiringEffectRules.Advance(ref guarded, [], 1, null!); } catch (ArgumentNullException) { rejected = true; }
        Require(rejected && guarded.Remaining == 1, "Invalid expiry callback changed current state.");
        Console.WriteLine("PASS episode-one expiring queues: 4,096 insertions, 4,096 expiry callbacks, and suspended/resumed tied-delay cases match original ordering.");
    }
    static void AppendState(IncrementalHash hash, TimedEffect current, List<TimedEffect> pending, bool present)
    {
        AppendRecord(hash, current);
        Span<byte> output = stackalloc byte[3];
        output[0] = present ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteUInt16LittleEndian(output[1..], (ushort)pending.Count);
        hash.AppendData(output);
        foreach (var record in pending) AppendRecord(hash, record);
    }
    static void AppendRecord(IncrementalHash hash, TimedEffect effect)
    {
        Span<byte> output = stackalloc byte[10];
        BinaryPrimitives.WriteUInt16LittleEndian(output, effect.Remaining);
        BinaryPrimitives.WriteUInt16LittleEndian(output[2..], effect.Type);
        BinaryPrimitives.WriteUInt16LittleEndian(output[4..], effect.Parameter);
        BinaryPrimitives.WriteUInt16LittleEndian(output[6..], effect.Arg0);
        BinaryPrimitives.WriteUInt16LittleEndian(output[8..], effect.Arg1);
        hash.AppendData(output);
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
