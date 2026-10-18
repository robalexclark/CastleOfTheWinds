using System.Text.Json;

namespace CastleOfTheWinds.Recovery;

public static class FixedItemNameSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/non-equipment-fixed-names-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path)); int count = 0;
        foreach (var row in oracle.RootElement.GetProperty("names").EnumerateArray())
        {
            var item = new byte[22]; item[0] = row.GetProperty("kind").GetByte(); item[1] = row.GetProperty("subtype").GetByte(); item[9] = row.GetProperty("flags").GetByte();
            if (FixedItemNameRecovery.ReadBaseName(games[0], item) != row.GetProperty("text").GetString()) throw new InvalidDataException("Fixed item name differs from native.");
            count++;
        }
        if (count != 24) throw new InvalidDataException("Fixed item-name cases missing.");
        var unsupported = new byte[22]; unsupported[0] = 16;
        try { FixedItemNameRecovery.ReadBaseName(games[0], unsupported); }
        catch (NotSupportedException) { Console.WriteLine($"PASS fixed non-equipment names:{count} native kind/flag cases; unsupported kinds refuse."); return; }
        throw new InvalidDataException("Unrecovered item kind received a substitute name.");
    }
}
