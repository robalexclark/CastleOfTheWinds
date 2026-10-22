using System.Text.Json;

namespace CastleOfTheWinds.Recovery;

public static class TableItemNameSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/non-equipment-table-names-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path)); int count = 0;
        byte[] data = new byte[65536]; games[0].Data(games[0].Segments[31]).CopyTo(data, 0); data.AsSpan(0x3d6c, 0x15).Clear();
        foreach (var row in oracle.RootElement.GetProperty("names").EnumerateArray())
        {
            var item = new byte[22]; item[0] = row.GetProperty("kind").GetByte(); item[1] = row.GetProperty("subtype").GetByte(); item[9] = row.GetProperty("flags").GetByte();
            if (item[0] is 1 or 2)
            {
                int knowledge = (item[0] == 1 ? 0x3d6c : 0x3d7c) + (item[1] >> 3);
                data[knowledge] = row.TryGetProperty("knowledgeKnown", out var known) && known.GetBoolean() ? (byte)(1 << (item[1] & 7)) : (byte)0;
            }
            else if (item[0] == 3)
            {
                data.AsSpan(0x4100, 3).Clear();
                if (row.TryGetProperty("knowledgeKnown", out var known) && known.GetBoolean()) data[0x4100 + (item[1] >> 3)] = (byte)(1 << (item[1] & 7));
            }
            item[11] = row.GetProperty("selector").GetByte();
            ushort countWord = row.GetProperty("countWord").GetUInt16(); item[14] = (byte)countWord; item[15] = (byte)(countWord >> 8);
            if (row.TryGetProperty("spellIndex", out var spellIndex))
            {
                ushort spell = spellIndex.GetUInt16(); item[16] = (byte)spell; item[17] = (byte)(spell >> 8);
                data[0x63e + spell * 12] = row.GetProperty("spellState").GetByte();
            }
            string actual = TableItemNameRecovery.ReadBaseName(games[0], item, data), expected = row.GetProperty("text").GetString()!;
            if (actual != expected) throw new InvalidDataException($"Table name differs from native: kind {item[0]}, subtype {item[1]}, flags {item[9]}, selector {item[11]}, expected '{expected}', got '{actual}'.");
            count++;
        }
        if (count != oracle.RootElement.GetProperty("cases").GetInt32() || count < 3800) throw new InvalidDataException("Table item-name cases missing.");

        var unknown = new byte[22]; unknown[0] = 99;
        try { TableItemNameRecovery.ReadBaseName(games[0], unknown, data); throw new InvalidDataException("Unsupported item kind received a table name."); }
        catch (ArgumentException error) when (error.GetType() == typeof(ArgumentException)) { }
        unknown[0] = 14; unknown[1] = 10; unknown[9] = 1; unknown[11] = 0;
        try { TableItemNameRecovery.ReadBaseName(games[0], unknown, data); }
        catch (ArgumentOutOfRangeException) { Console.WriteLine($"PASS table non-equipment names:{count} native subtype/quality/spell cases, including unflagged fallback names, kind13 rings and kind12 selectors; unknown wands and unrecovered paths match their native routes."); return; }
        throw new InvalidDataException("Invalid subtype received a table name.");
    }

}
