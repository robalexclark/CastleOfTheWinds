using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class TurnDriverSelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] data = new byte[65536];
        ItemStore.Put32(data, 0x4eb2, 1);
        var request = JsonSerializer.SerializeToElement(new
        {
            operation = "random",
            state = new { data = Convert.ToHexStringLower(data), records = new Dictionary<string, string>(), nextHandle = 0x6000 },
            input = new { bound = 0 }
        });
        var previous = OriginalRandomRules.Trace;
        bool leaked = false;
        Action<uint, ushort, RandomStep> outside = (_, _, _) => leaked = true;
        OriginalRandomRules.Trace = outside;
        try
        {
            if (OriginalRandomRules.Preview(1, 0) != new RandomStep(69070, 0) || leaked || OriginalRandomRules.Trace != outside)
                throw new InvalidDataException("RNG capability preview emitted a gameplay draw or changed the observer.");
            var output = JsonSerializer.SerializeToElement(TurnStepDriver.Step(games[0], request));
            if (output.GetProperty("evidenceReads").GetArrayLength() != 0)
                throw new InvalidDataException("A random step read runtime evidence.");
            var draws = output.GetProperty("randomDraws");
            if (draws.GetArrayLength() != 1 || draws[0].GetProperty("before").GetUInt32() != 1 ||
                draws[0].GetProperty("bound").GetUInt16() != 0 || draws[0].GetProperty("after").GetUInt32() != 69070 ||
                output.GetProperty("result").GetUInt16() != 0 || leaked || OriginalRandomRules.Trace != outside)
                throw new InvalidDataException("Step tracing lost a zero-bound draw or leaked observer state.");
            byte[] after = Convert.FromHexString(output.GetProperty("state").GetProperty("data").GetString()!);
            if (ItemStore.Read32(after, 0x4eb2) != 69070 || ItemStore.Read32(data, 0x4eb2) != 1)
                throw new InvalidDataException("Step output changed its source or lost RNG state.");
            var viewportSession = new OpeningGameSession(games[0], [45, 45, 45, 45], randomSeed: 0x12345678);
            ItemStore.Put(viewportSession.Data, 0x495e, 12); ItemStore.Put(viewportSession.Data, 0x4d68, 10);
            var viewportState = JsonSerializer.SerializeToElement(TurnStepDriver.ExportState(viewportSession)).GetProperty("state").Clone();
            var viewportRequest = JsonSerializer.SerializeToElement(new
            {
                operation = "queued-movement", state = viewportState, input = new { action = 1 }
            });
            var viewportOutput = JsonSerializer.SerializeToElement(TurnStepDriver.Step(games[0], viewportRequest));
            byte[] viewportData = Convert.FromHexString(viewportOutput.GetProperty("state").GetProperty("data").GetString()!);
            if (ItemStore.Word(viewportData, 0x495e) != 12 || ItemStore.Word(viewportData, 0x4d68) != 10)
                throw new InvalidDataException("Step hydration replaced the incoming viewport dimensions.");
            using var invalid = JsonDocument.Parse("{\"state\":{\"data\":\"\",\"records\":{},\"nextHandle\":24576},\"input\":{\"bound\":0}}");
            try { TurnStepDriver.Step(games[0], invalid.RootElement); }
            catch (InvalidDataException)
            {
                Console.WriteLine("PASS turn driver: zero-bound RNG trace, source isolation, observer restoration, viewport preservation and invalid state rejection.");
                return;
            }
            throw new InvalidDataException("Step driver admitted a truncated state.");
        }
        finally { OriginalRandomRules.Trace = previous; }
    }
}
