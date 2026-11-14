using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class SpellAnimationSelfTest
{
    static void CheckAsyncRandomTrace()
    {
        var previous = OriginalRandomRules.Trace;
        int parentDraws = 0;
        Action<uint, ushort, RandomStep> parent = (_, _, _) => parentDraws++;
        OriginalRandomRules.Trace = parent;
        try
        {
            async Task<int> Child(uint seed)
            {
                int draws = 0;
                OriginalRandomRules.Trace = (_, _, _) => draws++;
                await Task.Yield();
                OriginalRandomRules.Next(seed, 10);
                return draws;
            }
            int[] draws = Task.WhenAll(Task.Run(() => Child(1)), Task.Run(() => Child(2))).GetAwaiter().GetResult();
            if (!draws.SequenceEqual(new[] { 1, 1 }) || parentDraws != 0 || OriginalRandomRules.Trace != parent)
                throw new InvalidDataException("Async RNG traces crossed session contexts or lost their continuation.");
        }
        finally { OriginalRandomRules.Trace = previous; }
        if (OriginalRandomRules.Trace != previous) throw new InvalidDataException("RNG trace restoration failed.");
    }

    public static void Run(NeImage[] games)
    {
        CheckAsyncRandomTrace();
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/spell-animations-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0, points = 0;
        byte[] code = games[0].Data(games[0].Segments[21]);
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            bool healing = trace.GetProperty("kind").GetString() == "heal";
            uint random = trace.GetProperty("state").GetUInt32(); int reads = 0;
            var expected = trace.GetProperty("operations").EnumerateArray()
                .Where(op => op[0].ValueKind == JsonValueKind.Number && op[0].GetInt32() == (healing ? 31 : 20)).ToArray();
            List<SpellAnimationPoint> drawn = [];
            if (trace.GetProperty("enabled").GetBoolean() && trace.GetProperty("phase").GetInt32() == 1)
            {
                reads++;
                if (trace.GetProperty("getDC").GetBoolean())
                {
                    int start = trace.GetProperty("start").GetInt32(), step = trace.GetProperty("step").GetInt32();
                    do
                    {
                        drawn.AddRange(SpellAnimationRules.Batch(healing, 160, 224, ref random)); reads++;
                    } while (SpellAnimationRules.Continue(start, (start + (reads - 1) * step) % 8640000));
                }
            }
            if (random != trace.GetProperty("random").GetUInt32() || reads != trace.GetProperty("clockReads").GetInt32() || drawn.Count != expected.Length)
                throw new InvalidDataException($"Spell animation case{count} batch count/clock/RNG differs from native.");
            for (int i = 0; i < drawn.Count; i++)
            {
                var point = drawn[i]; var native = expected[i];
                int x = native[healing ? 4 : 2].GetInt32(), y = native[healing ? 3 : 1].GetInt32();
                if (point.X != x || point.Y != y) throw new InvalidDataException($"Spell animation case{count} point{i} differs from native.");
                if (healing)
                {
                    uint color = ItemColor(point.PaletteIndex);
                    if ((color & 65535) != native[1].GetUInt32() || (color >> 16) != native[2].GetUInt32())
                        throw new InvalidDataException($"Healing animation case{count} color{i} differs from native.");
                }
            }
            if (!healing)
            {
                var lines = trace.GetProperty("operations").EnumerateArray().Where(op => op[0].ValueKind == JsonValueKind.Number && op[0].GetInt32() == 19).ToArray();
                if (lines.Length != drawn.Count) throw new InvalidDataException("Shield line count differs from native.");
                for (int i = 0; i < drawn.Count; i++)
                    if (lines[i][1].GetInt32() != drawn[i].Y || lines[i][2].GetInt32() != unchecked((ushort)(drawn[i].X + 1)))
                        throw new InvalidDataException("Shield inversion line endpoint differs from native.");
            }
            points += drawn.Count; count++;
        }
        if (count != 48) throw new InvalidDataException("Spell animation cases missing.");
        Console.WriteLine($"PASS healing/shield animation rules: {count} native clock/gate/midnight cases, {points} points/colors/line endpoints and final gameplay RNG states.");
        uint ItemColor(byte index) => System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(0x2641 + index * 4));
    }
}
