using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class LastingAttributeEffectSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/lasting-attribute-effects-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            byte[] data = Convert.FromHexString(trace.GetProperty("before").GetString()!);
            var texts = PlayerAttributeEffects.Apply(data, games[0], trace.GetProperty("attribute").GetInt32(), trace.GetProperty("delta").GetInt16());
            if (!texts.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Lasting attribute effect case{count} messages differ from native.");
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetString()!);
            // Native stack and formatter scratch are incidental; all persistent player/world state is compared.
            foreach (var (offset, length) in new (int, int)[] { (0x96, 2), (0x32a, 8), (0xce2, 0x3000), (0x3cfa, 4), (0x4960, 512), (0x4c52, 0x98), (0x4ce8, 0xf6), (0x4eb2, 10) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Lasting attribute effect case{count} state{offset:x} differs from native.");
            if (!trace.GetProperty("refreshes").EnumerateArray().Select(value => value.GetInt32()).SequenceEqual(Enumerable.Repeat(trace.GetProperty("attribute").GetInt32() == 1 ? 1 : 0, 2)))
                throw new InvalidDataException("Original Lasting attribute effect no longer refreshes both derived mana/health changes.");
            count++;
        }
        if (count != 1536) throw new InvalidDataException("Lasting attribute effect cases missing.");
        Console.WriteLine($"PASS lasting Intelligence/Constitution effects: {count} native component wrapping, derived mana/health, original messages and death-state cases.");
    }
}
