using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class TimedEffectSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[16]);
        Require(Hash(code.AsSpan(0x3ef, 0x4e0 - 0x3ef)) == "8ec0335be27b78b3c791e20bc2e7ab1512744847e70e4652f7db28119f5d7db6", "Timed insertion source changed.");
        Require(Hash(code.AsSpan(0x627, 0x6fe - 0x627)) == "0a96bc1bf424b9235625c0789e7ead09349bde48477a3d7a54b6f7fc78575a64", "Timed expiry source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        ushort[] durations = [0, 1, 2, 3, 255, 32768, 65535];
        TimedEffect Record() => new(durations[Rand(durations.Length)], (ushort)Rand(65536), (ushort)Rand(65536), (ushort)Rand(65536), (ushort)Rand(65536));
        List<TimedEffect> Records() => Enumerable.Range(0, Rand(9)).Select(_ => Record()).OrderBy(effect => effect.Remaining).ToList();
        using var insert = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[4];
        for (int test = 0; test < 4096; test++)
        {
            var effects = Records();
            _ = effects.Count != 0 || Rand(2) != 0;
            _ = Rand(2); // Native capacity input does not change logical insertion.
            TimedEffectRules.Insert(effects, Record());
            BinaryPrimitives.WriteUInt16LittleEndian(output, (ushort)effects.Count);
            insert.AppendData(output[..2]);
            AppendRecords(insert, effects);
        }
        Require(Convert.ToHexStringLower(insert.GetHashAndReset()) == "659ff8b8a57b6b27a667592299f5e69f259417e78293ebcca8ffec1ee59e54ae", "Timed insertion differs from original instructions.");
        seed = 0x12345678;
        short[] stepValues = [short.MinValue, -1, 0, 1, 2, 4, 8];
        using var tick = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var invocations = new List<TimedEffect>();
        for (int test = 0; test < 4096; test++)
        {
            var effects = Records();
            bool present = effects.Count != 0 || Rand(2) != 0;
            short steps = stepValues[Rand(stepValues.Length)];
            invocations.Clear();
            bool released = TimedEffectRules.Advance(effects, steps, invocations.Add);
            output[0] = released ? (byte)1 : (byte)0;
            output[1] = present && !released ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], (ushort)effects.Count);
            tick.AppendData(output);
            AppendRecords(tick, effects);
            BinaryPrimitives.WriteUInt16LittleEndian(output, (ushort)invocations.Count);
            tick.AppendData(output[..2]);
            AppendRecords(tick, invocations);
        }
        Require(Convert.ToHexStringLower(tick.GetHashAndReset()) == "aea7330d385929d55f6246faa24e311a6a83b7addc3bd77dda1b33319b901e90", "Timed expiry/callback order differs from original instructions.");
        bool rejected = false;
        var guarded = new List<TimedEffect> { new(1, 2, 3, 4, 5) };
        try { TimedEffectRules.Advance(guarded, 1, null!); } catch (ArgumentNullException) { rejected = true; }
        Require(rejected && guarded[0].Remaining == 1, "Invalid timed callback changed queue.");
        CheckTimedDamage(games);
        Console.WriteLine("PASS episode-one timed queues: 4,096 insertion and 4,096 tick/expiry cases match native record and callback traces.");
    }
    static void CheckTimedDamage(NeImage[] games)
    {
        (int Segment, int Start, int End, string Hash)[] ranges = [
            (17, 0x627, 0x70a, "3db836786b89c47d23c0ae499270959c7d63974f7762dc9cd699fdf1e43f3b1d"),
            (17, 0x71a, 0x972, "19a06509c4d188e6dcd9ade800c3ea093c05ee7175fc879f0c2839b9cc4ca7f2"),
            (19, 0x2710, 0x2764, "801157c2ce440c1a36b4825f18e4385cf44d58ed9e9fbf0c942f9803a5295993"),
            (19, 0x268a, 0x26de, "797ffd5ce7f48a8c846a460a0500c6dbd178a7ee35d82217c36183abd8680154")];
        foreach (var range in ranges)
            Require(Hash(games[0].Data(games[0].Segments[range.Segment - 1]).AsSpan(range.Start, range.End - range.Start)) == range.Hash, "Timed damage source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        ushort[] parameters = [0, 1, 50, 32767, 32768, 65535];
        short[] stepValues = [-1, 0, 1, 2, 3, 8], resistances = [short.MinValue, -1, 0, 1, short.MaxValue];
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[12];
        for (int test = 0; test < 4096; test++)
        {
            var records = Enumerable.Range(0, Rand(9)).Select(_ => new TimedEffect((ushort)Rand(4), 32,
                parameters[Rand(parameters.Length)], (ushort)Rand(65536), (ushort)Rand(65536)))
                .OrderBy(effect => effect.Remaining).ToList();
            bool present = records.Count != 0 || Rand(2) != 0;
            short steps = stepValues[Rand(stepValues.Length)], health = unchecked((short)Rand(65536));
            short resistance = resistances[Rand(resistances.Length)];
            ushort phase = 0, refresh = 0, calls = 0;
            bool released = TimedEffectRules.Advance(records, steps, effect =>
            {
                var result = CombatRules.ApplyTimedDamage32(health, effect.Parameter, resistance);
                health = result.Remaining;
                if (result.DeathRequested) phase++;
                if (result.StatusRefreshRequested) refresh++;
                calls++;
            });
            output[0] = released ? (byte)1 : (byte)0;
            output[1] = present && !released ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteInt16LittleEndian(output[2..], health);
            BinaryPrimitives.WriteUInt16LittleEndian(output[4..], phase);
            BinaryPrimitives.WriteUInt16LittleEndian(output[6..], refresh);
            BinaryPrimitives.WriteUInt16LittleEndian(output[8..], calls);
            BinaryPrimitives.WriteUInt16LittleEndian(output[10..], (ushort)records.Count);
            hash.AppendData(output);
            AppendRecords(hash, records);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "c0063fd8496f185ef73e4c9226b48b3f26e56de60f446f44870b9754d06c9191", "Timed damage pipeline differs from native execution.");
        Console.WriteLine("PASS episode-one timed damage: 4,096 queue/handler/immunity/health integration cases match original execution.");
    }
    static void AppendRecords(IncrementalHash hash, IEnumerable<TimedEffect> records)
    {
        Span<byte> output = stackalloc byte[10];
        foreach (var effect in records)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(output, effect.Remaining);
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], effect.Type);
            BinaryPrimitives.WriteUInt16LittleEndian(output[4..], effect.Parameter);
            BinaryPrimitives.WriteUInt16LittleEndian(output[6..], effect.Arg0);
            BinaryPrimitives.WriteUInt16LittleEndian(output[8..], effect.Arg1);
            hash.AppendData(output);
        }
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
