using System.Text.Json;

namespace CastleOfTheWinds.Recovery;

public static class TableItemNameSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/non-equipment-table-names-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path)); int count = 0;
        foreach (var row in oracle.RootElement.GetProperty("names").EnumerateArray())
        {
            var item = new byte[22]; item[0] = row.GetProperty("kind").GetByte(); item[1] = row.GetProperty("subtype").GetByte(); item[9] = row.GetProperty("flags").GetByte();
            item[11] = row.GetProperty("selector").GetByte();
            ushort countWord = row.GetProperty("countWord").GetUInt16(); item[14] = (byte)countWord; item[15] = (byte)(countWord >> 8);
            string actual = TableItemNameRecovery.ReadBaseName(games[0], item), expected = row.GetProperty("text").GetString()!;
            if (actual != expected) throw new InvalidDataException($"Table name differs from native: kind {item[0]}, subtype {item[1]}, flags {item[9]}, selector {item[11]}, expected '{expected}', got '{actual}'.");
            count++;
        }
        if (count != 913) throw new InvalidDataException("Table item-name cases missing.");

        var unknown = new byte[22]; unknown[0] = 12; unknown[9] = 0;
        Refuses(() => TableItemNameRecovery.ReadBaseName(games[0], unknown), "Unknown item name received a substitute.");
        unknown[9] = 1; unknown[1] = 3; unknown[11] = 6;
        Refuses(() => TableItemNameRecovery.ReadBaseName(games[0], unknown), "Unrecovered kind 12 fallback received a substitute.");
        unknown[0] = 14; unknown[1] = 10; unknown[11] = 0;
        try { TableItemNameRecovery.ReadBaseName(games[0], unknown); }
        catch (ArgumentOutOfRangeException) { Console.WriteLine($"PASS table non-equipment names:{count} native subtype/quality cases; unknown and unrecovered paths refuse."); return; }
        throw new InvalidDataException("Invalid subtype received a table name.");
    }

    static void Refuses(Func<string> read, string error)
    {
        try { _ = read(); }
        catch (NotSupportedException) { return; }
        throw new InvalidDataException(error);
    }
}
